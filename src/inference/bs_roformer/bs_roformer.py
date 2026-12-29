"""BS-RoFormer (Lu et al., 2023) for one channel and one output; the modules keep the names of the original code, so its checkpoints load."""

import torch
import torch.nn.functional as F
from einops import rearrange
from rotary_embedding_torch import RotaryEmbedding
from torch import nn


class RMSNorm(nn.Module):
    def __init__(self, dim):
        super().__init__()
        self.scale = dim ** 0.5
        self.gamma = nn.Parameter(torch.ones(dim))

    def forward(self, x):
        return F.normalize(x, dim=-1) * self.scale * self.gamma


class FeedForward(nn.Module):
    def __init__(self, dim, mult=4):
        super().__init__()
        self.net = nn.Sequential(RMSNorm(dim), nn.Linear(dim, dim * mult), nn.GELU(), nn.Dropout(0.0), nn.Linear(dim * mult, dim), nn.Dropout(0.0))

    def forward(self, x):
        return self.net(x)


class Attention(nn.Module):
    def __init__(self, dim, heads, dim_head, rotary_embed):
        super().__init__()
        self.heads = heads
        self.rotary_embed = rotary_embed
        self.norm = RMSNorm(dim)
        self.to_qkv = nn.Linear(dim, heads * dim_head * 3, bias=False)
        self.to_gates = nn.Linear(dim, heads)
        self.to_out = nn.Sequential(nn.Linear(heads * dim_head, dim, bias=False), nn.Dropout(0.0))

    def forward(self, x):
        x = self.norm(x)
        q, k, v = rearrange(self.to_qkv(x), "b n (qkv h d) -> qkv b h n d", qkv=3, h=self.heads)
        out = F.scaled_dot_product_attention(self.rotary_embed.rotate_queries_or_keys(q), self.rotary_embed.rotate_queries_or_keys(k), v)
        out = out * rearrange(self.to_gates(x), "b n h -> b h n 1").sigmoid()
        return self.to_out(rearrange(out, "b h n d -> b n (h d)"))


class Transformer(nn.Module):
    def __init__(self, dim, heads, dim_head, rotary_embed):
        super().__init__()
        self.layers = nn.ModuleList([nn.ModuleList([Attention(dim, heads, dim_head, rotary_embed), FeedForward(dim)])])

    def forward(self, x):
        for attention, feed_forward in self.layers:
            x = attention(x) + x
            x = feed_forward(x) + x
        return x


class BandSplit(nn.Module):
    def __init__(self, dim, sizes):
        super().__init__()
        self.sizes = sizes
        self.to_features = nn.ModuleList([nn.Sequential(RMSNorm(size), nn.Linear(size, dim)) for size in sizes])

    def forward(self, x):
        return torch.stack([feature(band) for band, feature in zip(x.split(self.sizes, dim=-1), self.to_features)], dim=-2)


class MaskEstimator(nn.Module):
    def __init__(self, dim, sizes, depth):
        super().__init__()

        def layers(size):
            widths = [dim] + [dim * 4] * (depth - 1) + [size * 2]
            for index, (before, after) in enumerate(zip(widths, widths[1:])):
                yield nn.Linear(before, after)
                if index < depth - 1:
                    yield nn.Tanh()

        self.to_freqs = nn.ModuleList([nn.Sequential(nn.Sequential(*layers(size)), nn.GLU(dim=-1)) for size in sizes])

    def forward(self, x):
        return torch.cat([band(features) for features, band in zip(x.unbind(dim=-2), self.to_freqs)], dim=-1)


class BSRoformer(nn.Module):
    N_FFT, HOP = 2048, 512

    def __init__(self, dim, depth, heads, dim_head, freqs_per_bands, mask_estimator_depth):
        super().__init__()
        over_time, over_frequency = RotaryEmbedding(dim=dim_head), RotaryEmbedding(dim=dim_head)
        self.layers = nn.ModuleList([nn.ModuleList([Transformer(dim, heads, dim_head, over_time), Transformer(dim, heads, dim_head, over_frequency)])
                                     for _ in range(depth)])
        self.final_norm = RMSNorm(dim)
        sizes = [2 * freqs for freqs in freqs_per_bands]
        self.band_split = BandSplit(dim, sizes)
        self.mask_estimators = nn.ModuleList([MaskEstimator(dim, sizes, mask_estimator_depth)])

    def forward(self, audio):
        """(batch, samples) -> (batch, samples)."""
        window = torch.hann_window(self.N_FFT, device=audio.device)
        spectrum = torch.stft(audio, self.N_FFT, self.HOP, self.N_FFT, window=window, return_complex=True)
        x = self.band_split(rearrange(torch.view_as_real(spectrum), "b f t c -> b t (f c)"))
        batch = len(x)
        for over_time, over_frequency in self.layers:
            x = rearrange(over_time(rearrange(x, "b t f d -> (b f) t d")), "(b f) t d -> (b t) f d", b=batch)
            x = rearrange(over_frequency(x), "(b t) f d -> b t f d", b=batch)
        mask = rearrange(self.mask_estimators[0](self.final_norm(x)), "b t (f c) -> b f t c", c=2)
        spectrum = spectrum * torch.view_as_complex(mask.float().contiguous())
        spectrum[:, 0] = 0.0
        return torch.istft(spectrum, self.N_FFT, self.HOP, self.N_FFT, window=window, length=audio.shape[-1])

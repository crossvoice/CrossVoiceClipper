using CrossVoiceClipper.Host;

// CrossVoice Clipper Host: its command line is HostProgram (the desktop's named pipe, L1's loopback transport, L2's web client
// and launcher).
return await HostProgram.RunAsync(args, Console.Out, Console.Error);

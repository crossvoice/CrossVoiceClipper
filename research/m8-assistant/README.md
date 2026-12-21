# M8 · The assistant's requests

The requests that measure whether a local model picks what I ask the assistant for
([results](../../docs/crossvoice-clipper/reports/M8-MEASUREMENT-20261221.md)).

- `requests.json`: the 200 requests of the measurement, half in Spanish and half in English.
- `requests-dev.json`: 44 others, used to write the instructions and never counted.

Each request has its id, group, language, scene (`project`, `global`, or `injection`, with orders hidden in the data) and the answers that count as
right: the commands, or the topic or reason of an answer. The project they ask about is made up (`LiveAssistant.Scene`): no line, name or figure
is from a real one.

To run them, with a model file and a llama-server of Clipper's:

```powershell
CrossVoiceClipper.Tests.exe --live-assistant <llama-server.exe> "<graphics card>" <model.gguf> research\m8-assistant\requests.json <evidence folder> context=4096
```

It writes `answers.json`, with every answer, and `summary.json`, with the counts the report's bars read. Nothing is downloaded or sent.

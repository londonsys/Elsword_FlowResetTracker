# Learn the code step by step

Start with `FlowReset.cs`.

## FlowReset.cs

- `Scan`: calls the two independent image searches.
- `FindBuff`: finds the crystal and forwards the recognized numbers to the countdown.
- `FindResetMessage`: makes Reset green when a new message is detected.
- `KeyPressed`: makes Reset red when a skill key is pressed.
- `DrawReset` and `DrawBuff`: control colors and text.
- `SearchLeft` and `SearchHeight`: describe the search area as fractions of the screen.

## 3. Countdown.cs

Handles the Flow countdown, the one-second offset, and the protection against incorrect digit readings. `int?` means an integer or no value (`null`).

## Advanced files

`Recognition.cs`: image and digit recognition.
`Shared/Overlay.cs`: screen capture, Raw Input, drawing and settings. This is a local copy belonging only to this project.

Open the .csproj in Visual Studio and press Ctrl+Shift+B to build, or run Build.bat to publish.

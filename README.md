# Win Image or Gradient L Panel

[![Support this project on Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/dwainhsnickles)
[![Donate on PayPal](https://img.shields.io/badge/PayPal-Donate-003087?logo=paypal&logoColor=white)](https://paypal.me/YTDPlatinum)

A Windows Forms control that paints an **L-shaped surface** and edits itself. Drop `ImagePanel`
on a form and you get a design surface with its own editor — colors, gradients, images, filters,
rotation and flipping — all inside the Visual Studio designer, with a clean runtime surface that
shows only the finished design.

![WinL](screenshot.png)

## Features

- **L-shaped panel** — an image or gradient fills the arms of the L; the notch stays transparent
  to the host form's background.
- **Design-time editor** — a master panel hosted inside the control, visible only on the design
  surface. Switch between **Colors**, **Images** and **None** styles; each gets its own editor.
- **Colors editor** — back color with hex entry, four color shades, eight gradient fill modes
  (vertical, horizontal, diagonal, reverse diagonal, radial, diamond), per-shade weight bars.
- **Images editor** — browse/use/remove/reset, brightness, contrast, saturation, sharpen and blur
  sliders, pan X/Y with fine nudge buttons, and drag-the-picture-to-pan.
- **Rotation & flipping** — rotate 90° either way, mirror horizontal/vertical, reset — stored as
  transformation settings, lossless, and fully undoable.
- **Undo/redo** — every edit is a snapshot; Ctrl+Z style history buttons live in the editor header.
- **Toolbox clean** — `ImagePanel` is the only WinL control in the Toolbox; every supporting
  control is hidden with `[ToolboxItem(false)]` but keeps its own designer.

## Usage

```csharp
var panel = new ImagePanel
{
    Dock = DockStyle.Fill,
    BackgroundStyle = ImagePanel.LBackgroundStyle.Image,
    SourceImagePath = @"C:\Photos\background.png",
    ImageBrightness = 10,
    ImageContrast = 20
};
this.Controls.Add(panel);
```

Open the form in the Visual Studio designer and the editing surface is right there — pick a
background style and the matching editor appears.

## Requirements

- .NET 10, Windows Forms (`net10.0-windows`)
- Windows (WinForms)

## License

GPL-3.0 — see [LICENSE](LICENSE).

---

If this project saved you some time, you can leave a tip at
[ko-fi.com/dwainhsnickles](https://ko-fi.com/dwainhsnickles) (cards, no account needed) or
[paypal.me/YTDPlatinum](https://paypal.me/YTDPlatinum). Bug reports and pull requests are welcome.

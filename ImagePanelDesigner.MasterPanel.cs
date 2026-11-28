#nullable enable

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using Microsoft.DotNet.DesignTools.Designers.Behaviors;

namespace WinL
{
    public partial class ImagePanelDesigner
    {
        /// <summary>
        /// The interaction surface for the design-time master panel. The panel and its controls
        /// are real child controls, but a design surface claims mouse input for selection before
        /// it reaches them, so this glyph delivers the presses itself: radios toggle, buttons
        /// click, the brightness trackbar drags, and the collapsed panel moves.
        /// </summary>
        internal sealed class EditorMasterGlyph : Glyph
        {
            private readonly BehaviorService _behaviorService;
            private readonly ImagePanel _control;

            public EditorMasterGlyph(BehaviorService behaviorService, ImagePanel control)
                : base(new EditorMasterBehavior(behaviorService, control))
            {
                _behaviorService = behaviorService;
                _control = control;
            }

            private EditorMaster Panel => _control.MasterEditor;

            public override Rectangle Bounds
            {
                get
                {
                    Point origin = _behaviorService.ControlToAdornerWindow(_control);
                    Rectangle bounds = Panel.Bounds;

                    return new Rectangle(
                        origin.X + bounds.X,
                        origin.Y + bounds.Y,
                        bounds.Width,
                        bounds.Height);
                }
            }

            /// <summary>The deepest interactive control under an adorner point, if any.</summary>
            internal Control? HitControl(Point adornerPoint)
            {
                Point screen = _behaviorService.AdornerWindowPointToScreen(adornerPoint);
                Point controlPoint = _control.PointToClient(screen);
                Point local = new(
                    controlPoint.X - Panel.Left,
                    controlPoint.Y - Panel.Top);

                return FindInteractive(Panel, Panel, local);
            }

            /// <summary>
            /// The master panel's own tool control under a point. Controls added to the panel by
            /// hand are deliberately not returned: the design surface keeps them, so they can be
            /// selected, moved, resized and edited like any other child control.
            /// </summary>
            internal static Control? FindInteractive(EditorMaster master, Control root, Point point)
            {
                foreach (Control child in root.Controls)
                {
                    if (!child.Visible || !child.Enabled)
                    {
                        continue;
                    }

                    var rect = new Rectangle(child.Location, child.Size);

                    if (!rect.Contains(point))
                    {
                        continue;
                    }

                    Control? deeper = FindInteractive(master, child, new Point(
                        point.X - child.Location.X,
                        point.Y - child.Location.Y));

                    if (deeper is not null)
                    {
                        return deeper;
                    }

                    if (master.IsDesignerTool(child))
                    {
                        return child;
                    }
                }

                return null;
            }

            public override Cursor? GetHitTest(Point point)
            {
                if (!Panel.Visible || !Bounds.Contains(point))
                {
                    return null;
                }

                // Collapsed, the whole button is the drag surface.
                if (Panel.Collapsed)
                {
                    return Cursors.SizeAll;
                }

                // Otherwise only the panel's own tools are claimed. Everywhere else the press
                // goes to the design surface, so children inside the panel stay editable.
                return HitControl(point) is null ? null : Cursors.Hand;
            }

            public override void Paint(PaintEventArgs e)
            {
                // The panel paints its own border and accent line.
            }
        }

        internal sealed class EditorMasterBehavior : Behavior
        {
            private const int DragThreshold = 3;
            private const int CbShowDropdown = 0x014F;

            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

            private readonly BehaviorService _behaviorService;
            private readonly ImagePanel _control;

            private Button? _pressedButton;
            private Control? _slider;
            private Point _startPoint;
            private Point _grabOffset;
            private bool _captured;
            private bool _moved;
            private bool _draggingPanel;
            private bool _draggingValue;

            public EditorMasterBehavior(BehaviorService behaviorService, ImagePanel control)
            {
                _behaviorService = behaviorService;
                _control = control;
            }

            public override bool OnMouseDown(Glyph g, MouseButtons button, Point mouseLoc)
            {
                if (button != MouseButtons.Left || g is not EditorMasterGlyph glyph)
                {
                    return false;
                }

                if (glyph.GetHitTest(mouseLoc) is null)
                {
                    return false;
                }

                Control? target = glyph.HitControl(mouseLoc);

                if (target is RadioButton radio)
                {
                    // Toggling the radio runs the control's own CheckedChanged handler, which
                    // switches BackgroundStyle and the visible editor panel.
                    if (!radio.Checked)
                    {
                        radio.Checked = true;
                    }

                    _behaviorService.Invalidate();
                    return true;
                }

                _startPoint = ToControlPoint(mouseLoc);
                _moved = false;

                if (target is Button pressed)
                {
                    _pressedButton = pressed;
                    _captured = true;
                }
                else if (target is ComboBox combo)
                {
                    // The dropdown is its own window, so opening it is enough: the list keeps
                    // the design surface's presses and the choice lands back on the control.
                    // The managed DroppedDown setter can be ignored by the out-of-process
                    // designer, so the native show message goes in as well.
                    combo.Focus();

                    if (combo.IsHandleCreated)
                    {
                        SendMessage(combo.Handle, CbShowDropdown, IntPtr.Zero, IntPtr.Zero);
                    }

                    combo.DroppedDown = true;
                    _behaviorService.Invalidate();
                    return true;
                }
                else if (target is BrightnessTrackBar or TechTrackBar or TechScrollBar)
                {
                    // Every themed slider and the master scroll bar read a value from where
                    // the press landed, so a click jumps the handle and a drag follows it.
                    _slider = target;
                    _draggingValue = true;
                    _captured = true;
                    SetSliderValue(target, mouseLoc);
                    return true;
                }
                else if (_control.MasterEditor.Collapsed)
                {
                    _grabOffset = new Point(
                        _startPoint.X - _control.MasterEditor.Left,
                        _startPoint.Y - _control.MasterEditor.Top);
                    _draggingPanel = true;
                    _captured = true;
                }
                else
                {
                    // Expanded, the panel fills the notch and is positioned by the geometry, so
                    // there is nothing to drag.
                    return false;
                }

                _behaviorService.PushCaptureBehavior(this);
                return true;
            }

            public override bool OnMouseMove(Glyph glyph, MouseButtons button, Point mouseLoc)
            {
                if (!_captured)
                {
                    return false;
                }

                Point controlPoint = ToControlPoint(mouseLoc);

                if (!_moved &&
                    (Math.Abs(controlPoint.X - _startPoint.X) > DragThreshold ||
                     Math.Abs(controlPoint.Y - _startPoint.Y) > DragThreshold))
                {
                    _moved = true;

                    // Collapsed, a press on the restore button becomes a drag as soon as the
                    // pointer moves, so the button stays clickable and the panel stays movable.
                    if (_control.MasterEditor.Collapsed)
                    {
                        _pressedButton = null;
                        _grabOffset = new Point(
                            _startPoint.X - _control.MasterEditor.Left,
                            _startPoint.Y - _control.MasterEditor.Top);
                        _draggingPanel = true;
                    }
                }

                if (_draggingValue && _slider is not null)
                {
                    SetSliderValue(_slider, mouseLoc);
                    return true;
                }

                if (_draggingPanel)
                {
                    _control.MasterEditor.MoveTo(new Point(
                        controlPoint.X - _grabOffset.X,
                        controlPoint.Y - _grabOffset.Y));

                    _behaviorService.Invalidate();
                    return true;
                }

                return true;
            }

            public override bool OnMouseUp(Glyph? glyph, MouseButtons button, Point adornerCoordinates)
            {
                bool captured = _captured;

                if (_pressedButton is not null && !_moved)
                {
                    // PerformClick runs the button's own handler: Done, Minimize, Undo, ...
                    _pressedButton.PerformClick();
                }

                _pressedButton = null;
                _slider = null;
                _captured = false;
                _moved = false;
                _draggingPanel = false;
                _draggingValue = false;

                if (captured)
                {
                    _behaviorService.PopBehavior(this);
                }

                _behaviorService.Invalidate();
                return true;
            }

            private void SetSliderValue(Control slider, Point adornerPoint)
            {
                Point screen = _behaviorService.AdornerWindowPointToScreen(adornerPoint);
                Point local = slider.PointToClient(screen);

                switch (slider)
                {
                    case BrightnessTrackBar brightness:
                        brightness.SetValueFromPoint(local);
                        break;

                    case TechTrackBar track:
                        track.SetValueFromPoint(local);
                        break;

                    case TechScrollBar scroll:
                        scroll.SetValueFromPoint(local);
                        break;
                }
            }

            private Point ToControlPoint(Point point)
            {
                Point screen = _behaviorService.AdornerWindowPointToScreen(point);
                return _control.PointToClient(screen);
            }
        }
    }
}

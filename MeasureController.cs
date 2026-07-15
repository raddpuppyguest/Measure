using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;

namespace Measure;

public class MeasureController
{
    private enum State
    {
        Idle,
        WaitingForFirstClick,
        WaitingForSecondClick,
    }

    private readonly Configuration configuration;
    private readonly IGameGui gameGui;
    private readonly IChatGui chatGui;
    private readonly IKeyState keyState;
    private readonly IPluginLog log;

    private State state = State.Idle;
    private bool hotkeyWasDown;
    private bool leftMouseWasDown;
    private IntPtr gameWindowHandle = IntPtr.Zero;
    private Vector3 pointA;

    private bool overlayActive;
    private Vector3 overlayPointA;
    private Vector3 overlayPointB;
    private string overlayText = string.Empty;
    private DateTime overlayExpiry;

    public MeasureController(Configuration configuration, IGameGui gameGui, IChatGui chatGui, IKeyState keyState, IPluginLog log)
    {
        this.configuration = configuration;
        this.gameGui = gameGui;
        this.chatGui = chatGui;
        this.keyState = keyState;
        this.log = log;
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        var isTyping = ChatState.IsTextInputActive();

        var hotkeyIsDown = keyState.IsVirtualKeyValid(configuration.Hotkey) && keyState[configuration.Hotkey];
        var hotkeyJustPressed = hotkeyIsDown && !hotkeyWasDown;
        hotkeyWasDown = hotkeyIsDown;

        if (hotkeyJustPressed && !isTyping)
            Arm();

        if (state != State.Idle)
            PollForClick(suppressAction: isTyping);

        if (overlayActive && DateTime.Now >= overlayExpiry)
            overlayActive = false;
    }

    public void Arm()
    {
        state = State.WaitingForFirstClick;
        leftMouseWasDown = NativeMouse.IsLeftButtonDown();
        Echo("Click the first point.");
    }

    public void Draw()
    {
        DrawOverlay();
    }

    private void PollForClick(bool suppressAction)
    {
        var leftMouseIsDown = NativeMouse.IsLeftButtonDown();
        var justClicked = leftMouseIsDown && !leftMouseWasDown;
        leftMouseWasDown = leftMouseIsDown;

        if (!justClicked || suppressAction)
            return;

        if (gameWindowHandle == IntPtr.Zero)
            gameWindowHandle = Process.GetCurrentProcess().MainWindowHandle;

        if (!NativeMouse.IsWindowForeground(gameWindowHandle))
            return;

        if (!NativeMouse.TryGetClientCursorPos(gameWindowHandle, out var clientPos))
            return;

        HandleClick(clientPos);
    }

    private void HandleClick(Vector2 screenPos)
    {
        if (!gameGui.ScreenToWorld(screenPos, out var worldPos))
        {
            Echo("No surface under the cursor there — try again.");
            return;
        }

        if (state == State.WaitingForFirstClick)
        {
            pointA = worldPos;
            state = State.WaitingForSecondClick;
            Echo("Click the second point.");
        }
        else if (state == State.WaitingForSecondClick)
        {
            var dx = pointA.X - worldPos.X;
            var dz = pointA.Z - worldPos.Z;
            var yalms = MathF.Sqrt((dx * dx) + (dz * dz));

            Echo($"{yalms:F2} yalms");
            log.Information($"[Measure] Distance: {yalms:F2} yalms (A: {pointA}, B: {worldPos})");

            overlayActive = true;
            overlayPointA = pointA;
            overlayPointB = worldPos;
            overlayText = $"{yalms:F1} yalms";
            overlayExpiry = DateTime.Now.AddSeconds(configuration.OverlayDurationSeconds);

            state = State.Idle;
        }
    }

    private void DrawOverlay()
    {
        if (!overlayActive)
            return;

        var drawList = ImGui.GetForegroundDrawList();
        var color = ImGui.ColorConvertFloat4ToU32(configuration.OverlayColor);
        var shadow = ImGui.ColorConvertFloat4ToU32(new Vector4(0f, 0f, 0f, 1f));

        var hasScreenA = gameGui.WorldToScreen(overlayPointA, out var screenA);
        var hasScreenB = gameGui.WorldToScreen(overlayPointB, out var screenB);

        if (hasScreenA && hasScreenB)
            drawList.AddLine(screenA, screenB, color, 2f);

        var hasTextAnchor = hasScreenA || hasScreenB;
        var textAnchor = hasScreenA && hasScreenB ? (screenA + screenB) / 2f : hasScreenA ? screenA : screenB;

        if (!hasTextAnchor)
            return;

        var angle = 0f;
        var normal = new Vector2(0f, -1f);

        if (hasScreenA && hasScreenB)
        {
            var line = screenB - screenA;
            if (line.LengthSquared() > 0.0001f)
            {
                var dir = Vector2.Normalize(line);

                angle = MathF.Atan2(dir.Y, dir.X);
                if (angle > MathF.PI / 2f)
                    angle -= MathF.PI;
                else if (angle < -MathF.PI / 2f)
                    angle += MathF.PI;

                normal = new Vector2(-dir.Y, dir.X);
                if (normal.Y > 0f)
                    normal = -normal;
            }
        }

        var font = ImGui.GetFont();
        var fontSize = configuration.OverlayFontSize;
        var textSize = ImGui.CalcTextSize(overlayText) * (fontSize / ImGui.GetFontSize());
        const float padding = 6f;
        var textCenter = textAnchor + (normal * ((textSize.Y / 2f) + padding));

        AddTextRotated(drawList, font, fontSize, textCenter + new Vector2(1f, 1f), shadow, overlayText, angle);
        AddTextRotated(drawList, font, fontSize, textCenter, color, overlayText, angle);
    }

    private static void AddTextRotated(ImDrawListPtr drawList, ImFontPtr font, float fontSize, Vector2 center, uint col, string text, float angleRadians)
    {
        var textSize = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
        var topLeft = center - (textSize / 2f);

        var vtxStart = drawList.VtxBuffer.Size;
        drawList.AddText(font, fontSize, topLeft, col, text, 0f);
        var vtxEnd = drawList.VtxBuffer.Size;

        if (angleRadians == 0f || vtxEnd == vtxStart)
            return;

        var cosA = MathF.Cos(angleRadians);
        var sinA = MathF.Sin(angleRadians);
        var verts = drawList.VtxBuffer.AsSpan();

        for (var i = vtxStart; i < vtxEnd; i++)
        {
            var rel = verts[i].Pos - center;
            verts[i].Pos = center + new Vector2(
                (rel.X * cosA) - (rel.Y * sinA),
                (rel.X * sinA) + (rel.Y * cosA));
        }
    }

    private void Echo(string message)
    {
        if (configuration.EchoToChat)
            chatGui.Print($"[Measure] {message}");
    }
}

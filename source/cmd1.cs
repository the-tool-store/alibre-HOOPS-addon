using System;
using AlibreAddOn;
public class cmd1 : IAlibreAddOnCommand
{
    private IADAddOnCommandSite? commandSite;
    private bool isOutOfDate = true;
    public IADAddOnCommandSite CommandSite
    {
        get => commandSite!;
        set => commandSite = value;
    }
    public void putref_CommandSite(IADAddOnCommandSite pSite)
    {
        commandSite = pSite;
        if (commandSite.LegacyRenderingEngine())
            throw new InvalidOperationException("HOOPS");
    }
    public void On3DRender()
    {
        if (!isOutOfDate) return;
        var canvas = (IADAddOnCanvasDisplay)commandSite!.Begin3DDisplay(false);
        float[] verticesRaw = { -10, 0, 0, 10, 0, 0, 0, 10, 0 };
        float[] normalsRaw = { 0, 0, 1, 0, 0, 1, 0, 0, 1 };
        int[] indicesRaw = { 3, 0, 1, 2 };
        double[] transformRaw = {
        1, 0, 0,
        0, 1, 0,
        0, 0, 1,
        0, 0, 0
    };
        Array vertices = verticesRaw;
        Array normals = normalsRaw;
        Array indices = indicesRaw;
        Array transform = transformRaw;
        long segment = canvas.AddSubSegment(0, "TriangleSegment");
        canvas.SetSegmentTransform(segment, true, ref transform);
        canvas.SetSegmentColor(segment, 0, 200, 0, 255);
        canvas.DrawMesh(segment, ref vertices, ref normals, ref indices);
        commandSite!.End3DDisplay();
        isOutOfDate = false;
    }
    public void OnEscape() { commandSite!.Terminate(); }
    public void OnComplete() { isOutOfDate = true; commandSite!.InvalidateCanvas();
        commandSite!.Terminate();
    }
    public bool AddTab() => false;
    public string? TabName => null;
    public Array? Extents => null;
    public void OnShowUI(long hWnd) {
    }
    public void OnClick(int x, int y, ADDONMouseButtons b) { }
    public void OnDoubleClick(int x, int y) { }
    public void OnMouseDown(int x, int y, ADDONMouseButtons b) { }
    public void OnMouseMove(int x, int y, ADDONMouseButtons b) { }
    public void OnMouseUp(int x, int y, ADDONMouseButtons b) { }
    public void OnMouseWheel(double d) { }
    public void OnKeyDown(int c) { }
    public void OnKeyUp(int c) { }
    public void OnSelectionChange() { }
    public void OnTerminate() { }
    public bool IsTwoWayToggle() => false;
    public void OnRender(int hDC, int x, int y, int w, int h) => throw new NotImplementedException();
    bool IAlibreAddOnCommand.OnClick(int screenX, int screenY, ADDONMouseButtons buttons)
    {
        OnClick(screenX, screenY, buttons);
        return false;
    }
    bool IAlibreAddOnCommand.OnDoubleClick(int screenX, int screenY)
    {
        OnDoubleClick(screenX, screenY);
        return false;
    }
    bool IAlibreAddOnCommand.OnMouseDown(int screenX, int screenY, ADDONMouseButtons buttons)
    {
        OnMouseDown(screenX, screenY, buttons);
        return true;
    }
    bool IAlibreAddOnCommand.OnMouseMove(int screenX, int screenY, ADDONMouseButtons buttons)
    {
        OnMouseMove(screenX, screenY, buttons);
        return true;
    }
    bool IAlibreAddOnCommand.OnMouseUp(int screenX, int screenY, ADDONMouseButtons buttons)
    {
        OnMouseUp(screenX, screenY, buttons);
        return true;
    }
    bool IAlibreAddOnCommand.OnKeyDown(int keycode)
    {
        OnKeyDown(keycode);
        return true;
    }
    bool IAlibreAddOnCommand.OnKeyUp(int keycode)
    {
        OnKeyUp(keycode);
        return true;
    }
    bool IAlibreAddOnCommand.OnEscape()
    {
        OnEscape();
        return true;
    }
    bool IAlibreAddOnCommand.OnMouseWheel(double delta)
    {
        OnMouseWheel(delta);
        return true;
    }
}

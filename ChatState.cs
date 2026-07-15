using FFXIVClientStructs.FFXIV.Client.UI;

namespace Measure;

internal static class ChatState
{
    public static unsafe bool IsTextInputActive()
    {
        var module = RaptureAtkModule.Instance();
        return module != null && module->IsTextInputActive();
    }
}

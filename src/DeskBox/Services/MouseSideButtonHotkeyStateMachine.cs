// Copyright (c) DeskBox. All rights reserved.

using DeskBox.Platform;

namespace DeskBox.Services;

internal sealed class MouseSideButtonHotkeyStateMachine
{
    private bool _isHeld;
    private bool _suppressClick;

    public ReservedHotkeyEventDisposition Process(uint message, uint mouseData, uint flags, uint selectedButton)
    {
        if (message is not (Win32Helper.WM_XBUTTONDOWN or Win32Helper.WM_XBUTTONUP) ||
            (flags & (Win32Helper.LLMHF_INJECTED | Win32Helper.LLMHF_LOWER_IL_INJECTED)) != 0 ||
            (mouseData >> 16) != selectedButton)
        {
            return ReservedHotkeyEventDisposition.PassThrough;
        }

        if (message == Win32Helper.WM_XBUTTONDOWN && !_isHeld)
        {
            _isHeld = true;
            _suppressClick = true;
            return ReservedHotkeyEventDisposition.TriggerAndSuppress;
        }

        bool suppress = _suppressClick;
        if (message == Win32Helper.WM_XBUTTONUP)
        {
            Reset();
        }

        return suppress ? ReservedHotkeyEventDisposition.Suppress : ReservedHotkeyEventDisposition.PassThrough;
    }

    public void CancelSuppression() => _suppressClick = false;

    public void Reset()
    {
        _isHeld = false;
        _suppressClick = false;
    }
}

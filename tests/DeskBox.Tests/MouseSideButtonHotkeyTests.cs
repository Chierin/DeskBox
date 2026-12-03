using DeskBox.Services;

namespace DeskBox.Tests;

public sealed class MouseSideButtonHotkeyTests
{
    [Theory]
    [InlineData(1u, 2u)]
    [InlineData(2u, 1u)]
    public void SelectedPhysicalButton_TogglesOnceAndConsumesTheClick(uint selected, uint other)
    {
        var button = new MouseSideButtonHotkeyStateMachine();

        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(0x020B, other << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(0x020C, selected << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.TriggerAndSuppress, button.Process(0x020B, selected << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.Suppress, button.Process(0x020B, selected << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(0x020C, other << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.Suppress, button.Process(0x020C, selected << 16, 0, selected));
        Assert.Equal(ReservedHotkeyEventDisposition.TriggerAndSuppress, button.Process(0x020B, selected << 16, 0, selected));
    }

    [Theory]
    [InlineData(0x020Bu, 0x10000u, 1u)]
    [InlineData(0x020Bu, 0x10000u, 2u)]
    [InlineData(0x0201u, 0x10000u, 0u)]
    [InlineData(0x020Au, 0x10000u, 0u)]
    [InlineData(0x020Bu, 1u, 0u)]
    public void InjectedAndUnrelatedEvents_PassThrough(uint message, uint mouseData, uint flags)
    {
        var button = new MouseSideButtonHotkeyStateMachine();

        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(message, mouseData, flags, selectedButton: 1));
        Assert.Equal(ReservedHotkeyEventDisposition.TriggerAndSuppress, button.Process(0x020B, 0x10000, 0, selectedButton: 1));
    }

    [Fact]
    public void PostFailure_PassesEntireClickThroughAndAllowsTheNextClick()
    {
        var button = new MouseSideButtonHotkeyStateMachine();

        Assert.Equal(ReservedHotkeyEventDisposition.TriggerAndSuppress, button.Process(0x020B, 0x10000, 0, selectedButton: 1));
        button.CancelSuppression();
        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(0x020B, 0x10000, 0, selectedButton: 1));
        Assert.Equal(ReservedHotkeyEventDisposition.PassThrough, button.Process(0x020C, 0x10000, 0, selectedButton: 1));
        Assert.Equal(ReservedHotkeyEventDisposition.TriggerAndSuppress, button.Process(0x020B, 0x10000, 0, selectedButton: 1));
    }
}

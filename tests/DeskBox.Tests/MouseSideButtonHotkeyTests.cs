using DeskBox.Models;
using DeskBox.Services;

namespace DeskBox.Tests;

public sealed class MouseSideButtonHotkeyTests
{
    [Theory]
    [InlineData(0x05)]
    [InlineData(0x06)]
    public async Task SearchAcceptsAndReloadsSideButton(int virtualKey)
    {
        string dataDirectory = Path.Combine(Path.GetTempPath(), $"deskbox-search-hotkey-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dataDirectory);
        try
        {
            var settings = new SettingsService(dataDirectory);
            var localization = new LocalizationService(settings);
            using var search = new SearchHotkeyService(settings, localization, () => Task.CompletedTask);
            var activation = new GlobalHotkeyActivation(
                HotkeyActivationKind.MouseSideButton,
                new GlobalHotkeyGesture(HotkeyModifierKeys.None, virtualKey));

            Assert.True(search.TryApplyActivation(activation, out string? error), error);
            Assert.Equal(activation, search.CurrentActivation);
            Assert.False(SearchHotkeyService.UsesRegisterHotKeyChord(activation));

            await settings.FlushPendingSaveAsync();
            var reloaded = new SettingsService(dataDirectory);
            await reloaded.LoadAsync();
            Assert.Equal(activation, GlobalHotkeyService.NormalizeActivation(
                reloaded.Settings.Search.SearchHotkeyActivationKind,
                reloaded.Settings.Search.SearchHotkeyModifiers,
                reloaded.Settings.Search.SearchHotkeyKey));
        }
        finally
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }

    [Fact]
    public void SearchRejectsSideButtonAlreadyAssignedToMainHotkey()
    {
        string dataDirectory = Path.Combine(Path.GetTempPath(), $"deskbox-search-hotkey-conflict-{Guid.NewGuid():N}");
        var settings = new SettingsService(dataDirectory);
        var localization = new LocalizationService(settings);
        settings.Settings.Core.GlobalHotkeyEnabled = true;
        settings.Settings.Core.GlobalHotkeyActivationKind = HotkeyActivationKind.MouseSideButton;
        settings.Settings.Core.GlobalHotkeyModifiers = 0;
        settings.Settings.Core.GlobalHotkeyKey = 0x05;
        using var search = new SearchHotkeyService(settings, localization, () => Task.CompletedTask);
        GlobalHotkeyActivation previous = search.CurrentActivation;

        Assert.False(search.TryApplyActivation(GlobalHotkeyService.Mouse4Activation, out string? error));
        Assert.Equal(localization.T("Settings.Search.Hotkey.Status.GlobalHotkeyConflict"), error);
        Assert.Equal(previous, search.CurrentActivation);
    }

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

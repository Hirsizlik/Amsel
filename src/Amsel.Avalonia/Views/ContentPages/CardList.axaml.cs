using System;
using Amsel.Avalonia.ViewModels;
using Amsel.Avalonia.Views.Windows;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Amsel.Avalonia.Views.ContentPages;

public partial class CardList : ContentPage
{
    public CardList()
    {
        InitializeComponent();
    }

    private void OnSearchKeyUp(object? source, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            (DataContext as CardListViewModel)?.OnSearch();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            (DataContext as CardListViewModel)?.OnSearchClear();
        }
    }

    private void OnSearchHelpClicked(object? source, RoutedEventArgs e)
    {
        var help = new CardSearchHelpDialog();
        help.Show();
    }

    private void SetSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        e.Handled = true;
        (DataContext as CardListViewModel)?.OnSearch();
    }

    private void SetComboBoxOpened(object? sender, EventArgs e)
    {
        (DataContext as CardListViewModel)?.SetSearch = "";
        SetSearchBox.Focus();
    }

    private void OnSetSearchLosingFocus(object? sender, FocusChangingEventArgs e)
    {
        if (e.NewFocusedElement is ComboBoxItem)
        {
            e.TryCancel();
        }
    }
    private void OnCardListUnloaded(object? sender, RoutedEventArgs e)
    {
        // Reset SetSearch on page unload, resetting the sets in the dropdown
        // so the Set-Button in SetStatistic details keeps finding the set to preselect
        (DataContext as CardListViewModel)?.SetSearch = "";
    }

}

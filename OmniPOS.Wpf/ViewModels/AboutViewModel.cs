using System.Collections.Generic;
using System.Collections.ObjectModel;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class TourCardItem
{
    public string TourId { get; init; } = string.Empty;
    public NavPage TargetPage { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public int StepCount { get; init; }
    public bool IsCompleted { get; init; }
    public string ActionButtonLabel => IsCompleted
        ? TranslationService.Instance.T.TourRestartBtn
        : TranslationService.Instance.T.TourStartBtn;
}

public sealed class AboutViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public string AppVersion => UpdateService.GetCurrentVersion();
    public IReadOnlyList<string> Features => TranslationService.Instance.T.AboutFeatures;
    public ObservableCollection<TourCardItem> Tours { get; } = new();

    public RelayCommand<NavPage> OpenModuleCommand { get; }
    public RelayCommand<string> StartTourCommand { get; }
    public RelayCommand ResetToursCommand { get; }

    public AboutViewModel(MainViewModel main)
    {
        _main = main;
        OpenModuleCommand = new RelayCommand<NavPage>(p => _main.NavigateTo(p));
        StartTourCommand = new RelayCommand<string>(id =>
        {
            if (!string.IsNullOrWhiteSpace(id)) _main.StartTour(id);
        });
        ResetToursCommand = new RelayCommand(() =>
        {
            TourService.ResetProgress();
            RefreshTours();
        });

        TranslationService.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TranslationService.T))
            {
                OnPropertyChanged(nameof(Features));
                RefreshTours();
            }
        };

        RefreshTours();
    }

    public void RefreshTours()
    {
        Tours.Clear();
        bool isAr = TranslationService.Instance.IsArabic;
        var completed = TourService.LoadCompletedTourIds();

        foreach (var tour in TourService.AllTours)
        {
            if (!string.IsNullOrEmpty(tour.RequiredPerm) && !_main.HasPerm(tour.RequiredPerm))
                continue;

            var steps = TourService.GetStepsForUser(tour, _main.HasPerm);
            if (steps.Count == 0) continue;

            Tours.Add(new TourCardItem
            {
                TourId = tour.Id,
                TargetPage = tour.DefaultPage,
                Title = isAr ? tour.TitleAr : tour.TitleFr,
                Subtitle = isAr ? tour.SubtitleAr : tour.SubtitleFr,
                StepCount = steps.Count,
                IsCompleted = completed.Contains(tour.Id)
            });
        }
    }
}

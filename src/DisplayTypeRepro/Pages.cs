using System.Diagnostics;
using System.Reflection;
using CommunityToolkit.Maui.Core.Views;
using CommunityToolkit.Maui.Views;
using Microsoft.UI.Xaml.Controls;
using Windows.Media;

namespace DisplayTypeRepro;

public class MainPage : ContentPage
{
	const int videoCount = 100;

	static readonly TimeSpan titleTimeout = TimeSpan.FromSeconds(10);

	readonly MediaElement player = new() { ShouldMute = true, HeightRequest = 200, MetadataTitle = "First video", Source = MediaSource.FromResource("video.mp4") };
	readonly Label result = new() { FontAttributes = FontAttributes.Bold, AutomationId = "Result" };
	readonly Label timelines = new() { FontFamily = "Consolas", AutomationId = "Timelines" };

	public MainPage()
	{
		Title = "MediaElement display type repro";

		var version = typeof(MediaElement).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
		var startButton = new Microsoft.Maui.Controls.Button { Text = $"Open {videoCount} videos", AutomationId = "Start" };
		startButton.Clicked += async (_, _) =>
		{
			startButton.IsEnabled = false;
			await OpenVideosAsync();
			startButton.IsEnabled = true;
		};

		Content = new Microsoft.Maui.Controls.ScrollView
		{
			Content = new VerticalStackLayout
			{
				Padding = 20,
				Spacing = 12,
				Children =
				{
					new Label { FontSize = 16, Text = "Press the button. For each video, the page sets a new title and a new source, and then reads the title from the Windows system media controls until it is the new one. It reads the title in two ways: at once, and only while the display type is Music." },
					new Label { Text = $"CommunityToolkit.Maui.MediaElement {version}" },
					startButton,
					result,
					timelines,
					player
				}
			}
		};
	}

	async Task OpenVideosAsync()
	{
		if (player.Handler?.PlatformView is not MauiMediaElement platformView)
		{
			result.Text = "The player is not ready yet.";
			return;
		}

		var controls = platformView.Children.OfType<MediaPlayerElement>().Single().MediaPlayer.SystemMediaTransportControls;
		var uncheckedFailures = 0;
		var checkedFailures = 0;
		var missingTitles = 0;
		var lastError = string.Empty;
		timelines.Text = string.Empty;

		for (var video = 1; video <= videoCount; video++)
		{
			var title = $"Video {video}";
			var stopwatch = Stopwatch.StartNew();
			player.MetadataTitle = title;
			player.Source = MediaSource.FromResource("video.mp4");

			var didUncheckedReadThrow = false;
			var didCheckedReadThrow = false;
			var isTitleShown = false;
			var timeline = string.Empty;
			MediaPlaybackType? lastType = null;
			while (!isTitleShown && stopwatch.Elapsed < titleTimeout)
			{
				var updater = controls.DisplayUpdater;
				if (updater.Type != lastType)
				{
					lastType = updater.Type;
					timeline += $"  {stopwatch.ElapsedMilliseconds,3} ms {lastType}";
				}

				// What the device test did
				try
				{
					_ = updater.MusicProperties.Title == title;
				}
				catch (Exception exception)
				{
					didUncheckedReadThrow = true;
					lastError = $"{exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")}";
				}

				// The fix
				try
				{
					isTitleShown = updater.Type is MediaPlaybackType.Music && updater.MusicProperties.Title == title;
				}
				catch (Exception)
				{
					didCheckedReadThrow = true;
				}

				await Task.Delay(1);
			}

			uncheckedFailures += didUncheckedReadThrow ? 1 : 0;
			checkedFailures += didCheckedReadThrow ? 1 : 0;
			missingTitles += isTitleShown ? 0 : 1;
			if (didUncheckedReadThrow)
			{
				timelines.Text += $"{title,-9}{timeline}\n";
			}

			result.Text = $"Videos opened: {video}\n"
				+ $"Reading the title at once threw for {uncheckedFailures} videos\n"
				+ $"Reading the title only while the type is Music threw for {checkedFailures} videos\n"
				+ $"Videos whose title never appeared: {missingTitles}\n"
				+ lastError;
		}

		result.Text += "\nDone.";
	}
}

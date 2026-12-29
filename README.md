# MediaElement Windows display type repro

A small .NET MAUI app that shows why a Windows device test of [CommunityToolkit/Maui](https://github.com/CommunityToolkit/Maui) sometimes fails: `MediaMetadataWindowsTests.AStreamThatCannotSeekIsTheArtworkOfTheMediaItWasSetForAndOfTheNextOne`.

The bug is in the test, not in `MediaElement`. The app uses the released package [CommunityToolkit.Maui.MediaElement](https://www.nuget.org/packages/CommunityToolkit.Maui.MediaElement) 13.0.0 and only public API.

## Run it

Requirements: Windows 10 1809 or later, and the .NET 11 SDK with the MAUI workload.

```
dotnet run --project src/DisplayTypeRepro/DisplayTypeRepro.csproj
```

You can also open `src/DisplayTypeRepro/DisplayTypeRepro.csproj` in Visual Studio and press F5. The app is unpackaged, so no certificate is needed.

Press **Open 100 videos** and wait about 10 seconds. For each video, the page sets a new title and a new source. It then reads the title from the Windows system media controls until it is the new one, in two ways:

- at once, as the test does: `updater.MusicProperties.Title == title`
- only while the display type is `Music`: `updater.Type is MediaPlaybackType.Music && updater.MusicProperties.Title == title`

## Result

```
Videos opened: 100
Reading the title at once threw for 12 videos
Reading the title only while the type is Music threw for 0 videos
Videos whose title never appeared: 0
NotSupportedException: The request is not supported.  The media type has not been initialized.  Please provide a valid media type first in order to access these properties.
```

**Expected:** no read throws.

**Actual:** the first way throws for some of the videos. How many depends on the timing; it was 12 of 100 in both of our runs. In the device test, the same error is a `COMException`.

### Why it throws

The page also lists when the display type changed, for each video whose title could not be read:

```
Video 7      0 ms Music   94 ms Video  109 ms Music
```

When new media opens, Windows sets the display type to `Video`. A moment later, `MediaElement` publishes the title of the media and sets the type to `Music`. `MusicProperties` can only be read while the type is `Music`, so a read in between throws. Every title appears in the end.

## Environment used

- CommunityToolkit.Maui.MediaElement 13.0.0
- .NET MAUI 11.0.10, .NET SDK 11.0.101
- Windows 11 Pro 10.0.26300

`video.mp4` was generated with ffmpeg (`testsrc`, 2 seconds) for the toolkit's own tests.

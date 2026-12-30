---
title: "0008: Guess the wheel device in the browser"
status: proposed
---

# 0008: Guess the wheel device in the browser

Status: proposed, December 2026. For version 6: the pull request stays open until Mapsui 5.4 is released.

## Context

In Blazor every wheel event zoomed one full step. That is right for a mouse wheel, where one notch is one event. A touchpad sends dozens of small events for one gesture, so it zoomed far too fast ([#2033](https://github.com/Mapsui/Mapsui/issues/2033)). The browser does not say which device sent a wheel event.

Two fixes without guessing were built and dropped in December 2026:

- **Add up all deltas and step per 100 pixels.** A notch of a mouse wheel on macOS is about 4 pixels, so a Mac mouse needed some 25 notches for one step. It works fine today.
- **Step at once on the first event after a pause, then add up.** A single notch works, but a fast scroll with a Mac mouse still slows down, and a touchpad zooms a step on the lightest touch.

Any rule that suits both devices is a poor fit for one of them. MapLibre GL JS and OpenLayers guess the device from the stream of events for that reason. Leaflet does not guess.

The maintainer has no Mac and cannot test by hand. So the rules are taken from libraries that have used them for years, and are not made up here.

## Decision

- **`MouseWheelDeviceDetector` guesses the device** for every wheel event in Blazor. Its rules, with the library each comes from, are in the comment of that class.
- **A mouse wheel behaves as before**: one event is one step, in regular and in continuous mode. Nothing changes for a mouse that is recognised.
- **A touchpad zooms by its delta** through `Navigator.TouchpadZoom`. In regular mode the deltas are added up and the map steps to the next resolution per whole zoom level; in continuous mode every event zooms by its delta.
- **Other platforms are not changed.** The numbers are for browser pixels. Avalonia keeps its own adding up of deltas. A platform that knows the device, as WinUI may, should call `MouseWheelZoom` or `TouchpadZoom` without guessing.

## Where the numbers come from

Read from the sources on the `main` branches in December 2026: `src/ui/handler/scroll_zoom.ts` in MapLibre GL JS and `src/ol/interaction/MouseWheelZoom.js` in OpenLayers.

| Number | Meaning | Source |
|---|---|---|
| 4.000244140625 | a delta that is a multiple of this is a mouse wheel on macOS | MapLibre `wheelZoomDelta` |
| 4 pixels | a smaller delta is a touchpad | MapLibre and OpenLayers |
| 400 ms | a longer pause starts a new gesture and a new guess | MapLibre and OpenLayers `trackpadEventGap_` |
| 40 ms, product 200 | a second event this soon is a touchpad when delta times milliseconds is below 200 | MapLibre |
| 40 and 300 pixels | one line and one page, for browsers that do not report pixels | OpenLayers; MapLibre has the same 40 |
| 300 pixels per zoom level | touchpad speed, `MouseWheelAnimation.TouchpadTicksPerZoomLevel` of 3 | OpenLayers `deltaPerZoom_` |
| 3 | factor for a pinch, which arrives with the ctrl key set | OpenLayers, whose comment says Apple Maps and MapLibre use 3 and Google Maps 5 |

## Where Mapsui differs from the libraries

- **No timer.** MapLibre holds the first event of a gesture for 40 ms to see whether a second one follows. Mapsui takes it as a mouse wheel at once, as OpenLayers does, and corrects the guess on the second event. A touchpad swipe that starts with a delta of 4 pixels or more can so zoom one step too many.
- **The second event does not turn deltas of 40 pixels and more into a touchpad.** Blazor handles events that were waiting right after each other, so the time between them can be close to 0, and the product rule would then call a fast mouse wheel a touchpad. In MapLibre that mistake only changes the zoom speed a little. In Mapsui's regular mode the mouse would stop stepping per notch.
- **Regular mode has no counterpart.** Both libraries zoom without steps for a touchpad. Stepping per whole zoom level is Mapsui's own, to keep the exact resolutions that raster tiles are made for.
- **A wrong guess costs more in Mapsui.** A touchpad taken for a mouse zooms a step per event, the old bug, until the next pause. In the libraries it only changes the speed.

## Not tested

- **No real Mac touchpad, Mac mouse or Safari.** The unit tests use event streams that are modelled on what these devices send, not recordings.
- **The speed for a touchpad** in both modes and the pinch factor are OpenLayers' numbers. Nobody has felt them in Mapsui.

## For the next change

- **Get recordings first.** Log `deltaY`, `deltaMode`, `ctrlKey` and the time of wheel events for a swipe, a pinch and a mouse scroll on a Mac and on a Windows touchpad, and replace the modelled streams in `MouseWheelDeviceDetectorTests` with them. This turns a matter of taste into tests.
- **Tune the speed with `TouchpadTicksPerZoomLevel`**, not by changing the rules.
- **Read the two source files again** before changing a rule; they may have moved on.
- A possible later step is what OpenLayers does: zoom without steps during a touchpad gesture and go to the nearest resolution when it ends. That would make regular and continuous mode one mode for a touchpad.

## Consequences

- Blazor apps get a different wheel zoom for a touchpad in both modes. This is a change in behaviour and goes in version 6.
- New public API: `MouseWheelDeviceDetector`, `MouseWheelDevice`, `Navigator.TouchpadZoom` and `MouseWheelAnimation.TouchpadTicksPerZoomLevel`.
- A mouse that is taken for a touchpad needs three notches for a step. This is the failure to watch for in user reports.

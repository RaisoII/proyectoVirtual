# Autito VR – Unity Client

A Unity application for teleoperating a Wi-Fi RC rover in virtual reality, with real-time first-person (FPV) video streamed from the vehicle.

> **This repository is one application of the main project:**
> [**GeroInfante/esp32-vr-rover**](https://github.com/GeroInfante/esp32-vr-rover) — *Autito is a Dual-ESP32 RC rover with real-time FPV video streaming, teleoperated via Wi-Fi from a smartphone or Meta Quest 2 VR headset. Embedded Systems final project (UNS, 2026).*
>
> The firmware, hardware design and the rest of the system live in that repository. This repo contains the **Unity / VR front-end** that connects to the rover's ESP32 boards.

---

## Overview

The rover is built around two ESP32 boards: one handles motor/steering control and the other captures and streams camera video. Both are reachable through the rover's own Wi-Fi access point (default IP `192.168.4.1`).

This Unity project acts as the operator's cockpit:

- **Video in:** receives the JPEG video stream from the ESP32 camera over UDP and renders it on a (curved) projection surface inside a virtual car cabin.
- **Controls out:** reads a virtual **steering wheel** and **gear lever** manipulated with VR hands (or a keyboard for testing) and sends steering/throttle/gear commands to the ESP32 over WebSocket.
- **Immersion:** the ambient light of the scene reacts to the average color/brightness of the incoming video.

```
┌──────────────────────────┐   Wi-Fi (AP of the rover)   ┌────────────────────┐
│  Unity app               │                             │  ESP32 (control)   │
│  (Meta Quest 2 / Android)│ ── WebSocket :81 ─────────▶ │  steering/throttle │
│                          │                             └────────────────────┘
│  VR cockpit + steering   │                             ┌────────────────────┐
│  wheel + gear lever      │ ◀─ UDP video (JPEG) ─────── │  ESP32-CAM         │
└──────────────────────────┘                             └────────────────────┘
```

## Features

- VR cockpit with grabbable steering wheel and gear lever (XR Interaction Toolkit).
- Low-latency UDP video receiver with custom fragment reassembly and dropping of stale/incomplete frames.
- WebSocket control channel with automatic reconnection and send-rate limiting.
- Forward / reverse gear handling (`D` / `R`).
- Procedurally generated curved projection surface (windshield + side windows) with configurable dimensions and corner radii.
- Reactive ambient lighting driven by the video feed.
- Desktop testing tools: keyboard driving (WASD / arrows) and mouse-look cameras.
- Alternative video sources (MJPEG over HTTP/TCP, e.g. from an IP-camera app) for debugging without the rover.

## Requirements

- Unity (a version with support for **Android** build target and the packages below).
- Unity packages:
  - XR Interaction Toolkit
  - Input System
  - [NativeWebSocket](https://github.com/endel/NativeWebSocket)
- A Meta Quest 2 (or other Android device) for VR use, or the Unity Editor for desktop testing.
- The rover from [esp32-vr-rover](https://github.com/GeroInfante/esp32-vr-rover), powered on, with the device connected to its Wi-Fi network.

## Getting Started

1. Clone this repository and open it with Unity Hub.
2. Make sure the required packages are installed (see above).
3. Connect your computer or headset to the rover's Wi-Fi access point.
4. In the scene, check the inspector values:
   - `Esp32UnityController`: `host` (default `192.168.4.1`) and `port` (default `81`).
   - `Esp32CameraReceiver`: `host` (default `192.168.4.1`), `cameraPort` (default `5005`), and the target renderer/material.
   - `InputManager`: assign the `Esp32UnityController`, the steering wheel `Transform` and the gear lever `Transform`.
5. Press **Play** in the Editor, or build for **Android** and deploy to the Quest.

## Project Structure (`Assets/Scripts`)

| Script | Description |
|---|---|
| `Esp32UnityController.cs` | WebSocket client to the ESP32. Selects the `unity` driver, sends steering/throttle (rate-limited, only on change) and gear (`D`/`R`) messages, and auto-reconnects. |
| `InputManager.cs` | Converts the steering wheel's Y rotation and the gear lever's Z rotation into normalized steering (-1..1) and throttle values, detects reverse and forwards everything to the controller. |
| `Esp32CameraReceiver.cs` | UDP camera client (`START`/`STOP` + keep-alive). Reassembles fragmented JPEG frames (`AEC1` packets), applies them to a material texture and drives reactive ambient light. |
| `UdpVideoReceiver.cs` | High-performance UDP receiver on a background thread with a large socket buffer and periodic `PING_VR` registration. |
| `UdpFrameAssembler.cs` | Zero-allocation reassembler for fragmented JPEG frames; discards old, duplicate, incomplete and corrupt frames and exposes diagnostics. |
| `UdpVideoProtocol.cs` | Binary packet header definition and parser (little-endian, 24-byte header) shared with the ESP32 firmware. |
| `CameraReceiver.cs` | Low-latency MJPEG-over-TCP receiver (e.g. IP Webcam) with reactive ambient light; useful for testing without the rover. |
| `IPCameraStream.cs` | Simple polling-based IP camera texture loader using `UnityWebRequest`. |
| `CurvedProjectionSurface.cs` | Generates the asymmetric curved mesh (side windows, corners and windshield) used as the video screen. Runs in the Editor (`ExecuteAlways`). |
| `TorusHoleFilter.cs` | XR select/hover filter that prevents grabbing the steering wheel from inside its central hole. |
| `CarInputReader.cs` / `CarInputState.cs` | Keyboard input (WASD / arrow keys) with smoothed analog axes, for desktop testing. |
| `MouseLookController.cs` / `CamaraPOV.cs` | Mouse-driven camera rotation for desktop testing. |
| `SteeringWheelManager.cs` | Debug helper that inspects the steering wheel rotation. |

## Communication Protocols

### Control (WebSocket, `ws://<host>:81`)

On connection the client selects the Unity driver and sends a neutral control message:

```json
{"type":"select","driver":"unity"}
{"type":"control","data":{"steering":0,"throttle":0}}
```

During operation:

```json
{"type":"control","data":{"steering":0.35,"throttle":0.8}}
{"type":"control","data":{"gear":"R"}}
```

- `steering`: `-1` (full left) to `1` (full right)
- `throttle`: `0` to `1` (magnitude; direction is set by the gear)
- `gear`: `"D"` (drive) or `"R"` (reverse)

### Video (UDP)

- `Esp32CameraReceiver` sends `START` to the camera port (`5005`) every 2 s and receives packets with a 16-byte header (`AEC1` magic, frame id, frame length, part index, part count) followed by a JPEG fragment.
- `UdpVideoReceiver` / `UdpVideoProtocol` implement an alternative 24-byte-header protocol (magic `0x5256`, default port `8282`) with capture timestamps for latency measurements.

In both cases only the most recent complete frame is displayed, trading completeness for low latency.

## Desktop Testing Controls

| Input | Action |
|---|---|
| `W` / `↑`, `S` / `↓` | Forward / backward |
| `A` / `←`, `D` / `→` | Left / right |
| Left mouse button + drag | Look around (`MouseLookController`) |
| Right mouse button + drag | Look around (`CamaraPOV`) |

## Related

- Main project (firmware, hardware, documentation): <https://github.com/GeroInfante/esp32-vr-rover>

## Credits

Embedded Systems final project — Universidad Nacional del Sur (UNS), 2026.

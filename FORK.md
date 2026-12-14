# About this fork

This repository is a modified version of [YARG](https://github.com/YARC-Official/YARG)
(Yet Another Rhythm Game). YARG and YARG.Core are licensed under the GNU Lesser General
Public License v3.0 or later; see [LICENSE](LICENSE). This fork, including every change
listed below, is distributed under the same license.

The fork exists so that a separate game can use YARG for chart playback and calibration
through a small, published hook API, while staying as close to upstream YARG as possible.

## Changes from upstream

Upstream base: `YARC-Official/YARG` branch `dev`, commit `0143e93` (14 Dec 2026).

| Date | Change |
| --- | --- |
| 2026-12-14 | YARG's game scripts (`Assets/Script`) compile into their own assembly, `YARG.Game`, instead of `Assembly-CSharp`. Third-party plugin scripts they depend on (`Assets/Plugins/Scripts`, DOTween modules, Discord Game SDK, Haukcode.sACN) got assembly definitions so `YARG.Game` can reference them. No code was changed. |

## Building

Build exactly as upstream YARG (see [README.md](README.md)). Desktop builds must keep the
**Mono** scripting backend so the LGPL assemblies (`YARG.Core.dll`, `YARG.Game.dll`) ship
as separate, replaceable DLLs.

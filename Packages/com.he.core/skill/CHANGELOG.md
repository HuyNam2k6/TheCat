# Changelog

All notable changes to **He Core Framework (`com.he.core`)** will be documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.1.0] - 2026-12-05

### Added
- **Bundled Unity AI Agent Skills (`AgentSkills~/`):** Added the 33 official Unity Technologies agent skills (`unity-plugin` v0.1.9-beta) inside a UPM-hidden `AgentSkills~/` directory so Unity ignores them completely during package import.
- **Cross-Platform 1-Click Installers:** Added `AgentSkills~/install-skills.ps1` (Windows PowerShell) and `AgentSkills~/install-skills.sh` (macOS/Linux) supporting global (`~/.agents/skills` + `~/.gemini/config/plugins/unity`), skills-only, plugin-only, project-local, and dry-run modes.

## [1.0.0] - 2026-12-05

### Added
- **Patterns (`He.Core.Patterns`):** `Singleton<T>`, `PersistentSingleton<T>`, `RegulatorSingleton<T>`, and scoped `ServiceLocator` (Global / Scene / GameObject).
- **Events (`He.Core.Events`):** Zero-GC struct `EventBus<T>` with `EventBinding<T>` and Domain Reload cleanup, plus ScriptableObject Event Channels (`VoidEventChannelSO`, `EventChannelSO<T>`, typed primitives, and `GameEventListener` components).
- **Pooling (`He.Core.Pooling`):** Zero-GC `ComponentPool<T>` built on `UnityEngine.Pool.ObjectPool<T>`, `IPoolable`, `PooledObject` with Unity 6 `Awaitable` auto-release, and `PrefabPoolManager`.
- **State Machine (`He.Core.StateMachines`):** Generic `StateMachine`, `IState`, `BaseState`, `IPredicate`, `FuncPredicate`, `ITransition`, and `Transition` with zero per-frame allocations.
- **Timers (`He.Core.Timers`):** `Timer`, `CountdownTimer`, `StopwatchTimer`, `FrequencyTimer`, and PlayerLoop-driven `TimerManager`.
- **Audio (`He.Core.Audio`):** `SoundDataSO`, pooled `SoundEmitter`, and `AudioManager` with voice limiting, pitch/volume variance, and `Awaitable` music crossfades.
- **Save/Load (`He.Core.SaveLoad`):** Modular `ISerializer` (`JsonUtilitySerializer`), `IDataService` (`FileDataService` with atomic writes and Unity 6 `Awaitable` async I/O), `ISaveable`, and `SaveLoadManager`.
- **Utilities & Attributes (`He.Core.Extensions`, `He.Core.Attributes`):** Vector, Transform, GameObject, LayerMask, Collection, and Math extensions; `[ReadOnly]`, `[Required]`, `[MinMaxSlider]`, and `[InspectorButton]` attributes with custom Unity Editor drawers.
- **Tests & Samples:** NUnit Runtime test suite (`He.Core.Tests`) and `Samples~/QuickStart` showcase.

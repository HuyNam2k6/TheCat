# He Core Framework (`com.he.core`)

Reusable, zero-GC modular **Unity 6 LTS (`6000.0+`)** UPM package containing core gameplay and systems architecture shared across multiple Unity projects.

---

## Installation

### Option A — Local Disk Package (Instant cross-project sync)
1. Open your Unity 6 project → **Window → Package Manager**.
2. Click **`+` → Add package from disk...**
3. Select `E:\Tài nguyên\UnityCorePackage\package.json`.

Or add directly to `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.he.core": "file:E:/Tài nguyên/UnityCorePackage"
  }
}
```

### Option B — Git URL (Recommended for teams & CI)
Push this folder to a private/public Git repository, then in **Package Manager → `+` → Add package from git URL...**:
```text
https://github.com/<your-org>/unity-core-package.git#v1.0.0
```

### Assembly Definition Reference
If your game uses `.asmdef` files, add `"He.Core"` to `references`. Projects without `.asmdef` reference `He.Core` automatically (`autoReferenced: true`).

---

## Included Modules

| Module | Namespace | Key Types |
| :--- | :--- | :--- |
| **Lifecycle** | `He.Core` | `CoreLifecycle` (Fast Enter Play Mode / Disabled Domain Reload safe) |
| **Patterns** | `He.Core.Patterns` | `Singleton<T>`, `PersistentSingleton<T>`, `RegulatorSingleton<T>`, `ServiceLocator`, `ServiceManager` |
| **Events** | `He.Core.Events` | Zero-GC `EventBus<T>`, `EventBinding<T>`, `VoidEventChannelSO`, `EventChannelSO<T>`, typed channels & listeners |
| **Pooling** | `He.Core.Pooling` | `ComponentPool<T>` (wraps `UnityEngine.Pool`), `IPoolable`, `PooledObject` (`Awaitable` auto-release), `PrefabPoolManager` |
| **State Machine** | `He.Core.StateMachines` | `StateMachine`, `IState`, `BaseState`, `FuncPredicate`, `TriggerPredicate`, `Transition` |
| **Timers** | `He.Core.Timers` | PlayerLoop-driven `TimerManager`, `CountdownTimer`, `StopwatchTimer`, `FrequencyTimer`, `PlayerLoopUtils` |
| **Audio** | `He.Core.Audio` | `SoundDataSO`, pooled `SoundEmitter`, `AudioManager` (voice stealing + `Awaitable` music crossfade) |
| **Save/Load** | `He.Core.SaveLoad` | `ISerializer`, `JsonUtilitySerializer`, `FileDataService` (atomic write + off-thread `Awaitable`), `ISaveable`, `SaveLoadManager` |
| **Extensions** | `He.Core.Extensions` | `VectorExtensions`, `TransformExtensions`, `GameObjectExtensions`, `LayerMaskExtensions`, `CollectionExtensions`, `MathExtensions` |
| **Attributes** | `He.Core.Attributes` | `[ReadOnly]`, `[Required]`, `[MinMaxSlider(min, max)]`, `[InspectorButton]` + custom Editor drawers |

---

## Quick Usage Snippets

### 1. Generic Singletons & Scoped Service Locator
```csharp
using He.Core.Patterns;

public class GameManager : PersistentSingleton<GameManager> { }

// Global / Scene / GameObject cascading Service Locator
ServiceLocator.Global.Register<ISaveService>(saveService);
ServiceLocator.For(this).Get(out ISaveService resolved);
```

### 2. Zero-GC Struct EventBus
```csharp
using He.Core.Events;

public readonly struct DamageEvent : IEvent
{
    public readonly int Amount;
    public DamageEvent(int amount) => Amount = amount;
}

// Cache binding once; register/deregister in OnEnable/OnDisable
private EventBinding<DamageEvent> m_Binding;
private void Awake() => m_Binding = new EventBinding<DamageEvent>(e => Debug.Log(e.Amount));
private void OnEnable() => EventBus<DamageEvent>.Register(m_Binding);
private void OnDisable() => EventBus<DamageEvent>.Deregister(m_Binding);

// Raise anywhere with zero heap allocation
EventBus<DamageEvent>.Raise(new DamageEvent(25));
```

### 3. Object Pooling (`UnityEngine.Pool` + `Awaitable`)
```csharp
using He.Core.Pooling;

PrefabPoolManager.Instance.Prewarm(bulletPrefab, 32);
GameObject bullet = PrefabPoolManager.Instance.Spawn(bulletPrefab, firePoint.position, firePoint.rotation);
PrefabPoolManager.Instance.DespawnAfter(bullet, 2.5f);
```

### 4. Generic State Machine & PlayerLoop Timers
```csharp
using He.Core.StateMachines;
using He.Core.Timers;

var fsm = new StateMachine();
var attackTrigger = new TriggerPredicate();
var cooldown = new CountdownTimer(1.5f);

fsm.AddTransition(idleState, attackState, attackTrigger);
fsm.AddTransition(attackState, idleState, () => cooldown.IsFinished);
fsm.SetState(idleState);
```

### 5. Pooled Audio & Atomic Save/Load
```csharp
using He.Core.Audio;
using He.Core.SaveLoad;

AudioManager.Instance.PlaySound(hitSoundData, hitPoint);
await AudioManager.Instance.CrossfadeMusicAsync(bossThemeClip, fadeDuration: 1.5f);

var saveManager = new SaveLoadManager(new FileDataService(obfuscationKey: "optional-key"));
saveManager.Register(playerProfileSaveable);
await saveManager.SaveSlotAsync("slot_1");
```

---

## Running Unit Tests
1. In your Unity project's `Packages/manifest.json`, add `"com.he.core"` to `"testables"`:
   ```json
   {
     "dependencies": {
       "com.he.core": "file:E:/Tài nguyên/UnityCorePackage"
     },
     "testables": [
       "com.he.core"
     ]
   }
   ```
2. Open **Window → General → Test Runner** → run `He.Core.Tests`.

---

## Bundled Unity AI Agent Skills (`AgentSkills~/`)
This repository also ships **33 official Unity game-development agent skills** (`AgentSkills~/unity-plugin/`) inside a UPM-ignored `~` folder so you can clone this single repo onto any new machine and set up both the Unity Core Package and AI skills in one command:

```powershell
# Windows (PowerShell)
.\AgentSkills~\install-skills.ps1
```
```bash
# macOS / Linux
./AgentSkills~/install-skills.sh
```

See `AgentSkills~/README.md` for full options (`-Target SkillsOnly`, `-ProjectDir`, `-DryRun`) and the complete list of 33 skills.

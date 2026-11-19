# 🎮 Majingari Framework

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6.3%2B-black?style=flat-square&logo=unity" alt="Unity 6.3+"/>
  <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" alt="MIT License"/>
  <img src="https://img.shields.io/badge/Version-1.0.0-blue?style=flat-square" alt="Version"/>
</p>

The Majingari Framework is a modular foundation designed to streamline game initialization, player management. It is built using patterns familiar to Unreal Engine developers, providing a structured approach to Unity development

---

## 📑 Table of Contents

- [Architecture Overview](#️-architecture-overview-ue-comparison)
- [Getting Started](#-getting-started)
- [Core Systems](#-core-systems)
  - [World Configuration & Game Modes](#1-world-configuration--game-modes)
  - [Game Mode Manager](#2-game-mode-manager)
  - [Player System](#3-player-system)
  - [Game State](#4-game-state)
  - [Network Play](#5-network-play)
- [Advanced Features](#️-advanced-features)
  - [Cross-Scene References](#-cross-scene-references)
  - [Level Streaming & Loading](#-level-streaming--loading)
  - [HUD & UI Widget System](#️-hud--ui-widget-system)
  - [Networking System](#-networking-system)
  - [Save System](#-save-system)
  - [Localization (Legacy)](#-localization-legacy)
  - [Utilities](#-utilities)
- [License](#-license)

---

## 🏛️ Architecture Overview (UE Comparison)

The framework adopts Unreal's decoupled architecture, separating data, rules, and physical representations.

| Feature | Unreal Engine Equivalent | Majingari Framework | Lifetime |
| :--- | :--- | :--- | :--- |
| **Global Manager** | `GameInstance` | `GameInstance` | Application |
| **Level Rules** | `GameMode` | `GameModeManager` | Per-Level |
| **Input & Logic** | `PlayerController` | `PlayerController` | Per-GameMode |
| **Player Data** | `PlayerState` | `PlayerState` | Per-GameMode |
| **Physical Body** | `Pawn` | `Pawn` / `PlayerPawn` | Whoever spawns it |
| **Input Handler** | `PlayerInput` | `PlayerInput` | With its PlayerController |
| **HUD** | `HUD` | `HUD` | Application |
| **Global Data** | `GameState` | `GameState` | Per-GameMode |

---

## 🚀 Getting Started

To begin using the framework, you must set up the **World Settings**: the project's boot configuration, like Unreal's *Maps & Modes* project settings. There is exactly one per project, edited in **Project Settings > Majingari Framework**.

> [!TIP]
> **Majingari Framework > Get World Settings** opens that page.

1.  **Create Settings:** on that page, **Create World Settings...** asks for a folder (any folder; it doesn't need to be `Resources`) and creates `GameWorldSettings.asset` there, with working defaults beside it: a `PersistentGameInstance`, a default HUD, and a `WorldConfig` whose default GameMode has default GameState, PlayerController and PlayerState prefabs. To use an asset you already have, pick it in the **World Settings** field instead.
2.  **Assign Game Instance:** Ensure a **Game Instance** (such as the provided `PersistentGameInstance`) is assigned to the settings asset.
3.  **Attach World Config:** Create and attach a `WorldConfig` ScriptableObject to define how your scenes behave.
4.  **Player Prefabs:** each GameMode names its own **PlayerController** and **PlayerState** prefabs (see [Game Mode Manager](#2-game-mode-manager)); its players live as long as it does.
5.  **HUD (optional):** Set the **HUD** prefab: the game's UI, made once at boot and kept for the whole game (see [HUD & UI Widget System](#️-hud--ui-widget-system)).
6.  **PSO Warmup (optional):** **Majingari Framework > Create PSO Warmup Config** creates one next to the settings and sets it on them. Give it a `GraphicsStateCollection` per platform, recorded on the device: a development build has a recorder (F11 opens its UI Toolkit panel; nothing is made until then) that saves `persistentDataPath/RecordedPSO/pso_<time>.graphicsstate`, or call `GraphicsStateCollection.BeginTrace`, `EndTrace` and `SaveToFile` yourself. Before the first scene the framework warms up every graphics state in it, behind the config's warmup screen, and logs how long it took; a collection recorded on another graphics API is skipped. A shader used both by what is built into the app and by what streams in Addressables bundles ships twice, as two objects, and a recording warms only the copy that ships beside it: put the built-in states in the entry's **Collection** and the streamed ones in its **Addressable Collection** (an Addressable recording, loaded at boot and kept loaded so its bundles' shaders stay warm). Better still, give each side its own shaders so none ships twice.

The registered settings are stored with the project settings (the way XR Plug-in Management stores its settings). Every player build carries them as a preloaded asset, so they are loaded before the first scene and the framework boots from them; a build without settings fails. A project upgraded from an older version (settings in `Resources`) has its one `GameWorldSettings` registered automatically; move it out of `Resources` afterwards, or a build ships it twice.

**Playing in the editor:** **Majingari Framework > Play With Framework** (Ctrl+Alt+P, also on the toolbar) enters Play Mode with the framework booted; plain Play leaves it off. Unity's Multiplayer Play Mode virtual players always boot it, since they only play when the main editor does, and they save apart from it (`persistentDataPath/VirtualPlayers/<name>/Saves`), so each is a player of its own (`MultiplayerPlayMode` says which instance is running).

---

## 🌍 Core Systems

### **1. World Configuration & Game Modes**
Whoever loads a level names the GameMode it runs there, like Unreal's `?game=` (`LevelManager.LoadLevelAsync(scene, gameMode)`, `ActivateLevel(scene, gameMode)`, or the `LoadLevel` node's GameMode). One level can then be played in several GameModes, and one GameMode in several levels. A level loaded without one runs the **WorldConfig**'s:
*   **Map List:** per scene, its **GameModeManager** (when the loader names none) and its **streaming levels**: the Addressable scenes streamed in on top of it, such as its environment (what is seen, lit and collided with). `LevelManager.StreamingLevelsOf(scene)` gives them to the `LevelStreamer`; whoever travels decides when.
*   **Default Game Mode:** A fallback mode used for any scene not explicitly listed.

### **2. Game Mode Manager**
The **GameModeManager** is a ScriptableObject that defines the "rules" for a level, like Unreal's GameMode. It runs where the authority is: offline on this device, in a network session on the server (a client runs none, and gets what the server spawns). It manages:
*   **Managers:** Instantiates your `GameState` prefab.
*   **Players:** logs each player in with a **PlayerController** and a **PlayerState** made from its own prefabs (like Unreal's `PlayerControllerClass` and `PlayerStateClass`). They live as long as the GameMode: when it ends they go with it, and the next GameMode logs everyone in again. Nothing is copied over: anything that must outlast a GameMode belongs elsewhere (a save, a GameInstance service), not on the PlayerController or PlayerState.

A subclass starts and ends its game in `StartPlay()` and `EndPlay()`, and follows its players with `OnPlayerJoined` (logged in), `OnPlayerArrived` (their device is in the level: spawn what they play with, like Unreal's `HandleStartingNewPlayer`) and `OnPlayerLeft`. Offline, the first local player is logged in as the GameMode starts and arrives at once.

To keep players across games (a party game's minigames), play them in one GameMode: a runner per game and additive level loading, rather than a GameMode per game. The HUD belongs to no GameMode: there is one for the whole game.

### **3. Player System**
The framework decouples player logic into distinct components, mirroring Unreal Engine's player architecture. The GameMode makes the first two for each player and removes them when the player leaves or the GameMode ends:
*   **PlayerController:** The player's will: possesses a pawn and links input to state. On the device that plays it (offline, or its owner in a session) it is local: it makes the player's **PlayerInput** (its optional prefab) and runs its optional **CameraHandler**, and `PlayerAccessor` finds it.
*   **PlayerState:** The player's data in the game.
*   **PlayerPawn:** The player's body in the world, spawned by whoever the game decides and possessed with `Possess`.

#### **PlayerAccessor API**
Use the **PlayerAccessor** utility for easy access to player components from any script:
```csharp
// Main player shortcuts
var pawn = PlayerAccessor.GetMainPlayerPawn<MyPawn>();
var controller = PlayerAccessor.GetMainPlayerController<MyController>();
var input = PlayerAccessor.GetMainPlayerInput<MyInput>();
var state = PlayerAccessor.GetMainPlayerState<MyState>();

// Safe try-get patterns
if (PlayerAccessor.TryGetPlayerController<MyController>(out var ctrl)) {
    ctrl.DoSomething();
}

// Multi-player support (by index)
var player2Pawn = PlayerAccessor.GetPlayerPawn<MyPawn>(index: 1);
int playerCount = PlayerAccessor.GetPlayerCount();
```

#### **Possession & Lifecycle**
A PlayerController lives as long as its GameMode. Override its hooks to respond:
```csharp
public class MyController : PlayerController {
    // This device plays the player now (camera and input are up): start what only their device does
    protected override void OnLocalStart() {
        var input = GetInput<MyInput>();
    }

    // This device stops playing them (the controller is going)
    protected override void OnLocalStop() { }

    // Called when possessing/unpossessing a pawn (also works mid-GameMode)
    protected override void OnPossess(PlayerPawn pawn) { }
    protected override void OnUnPossess(PlayerPawn pawn) { }
}

// Switch pawns at runtime
controller.Possess(newPawn);
controller.UnPossess();
```

#### **Spawning Additional Players**
Offline, the GameMode logs in player 0 as it starts. A split-screen game keeps its own count of local players (in its GameInstance, say) and its GameMode subclass logs in the others:
```csharp
public class PartyMode : GameModeManager {
    protected override void OnPlayerJoined(PlayerController player) {
        // Player 0 is in: the others join them.
        if (player.PlayerIndex == 0) {
            for (int i = 1; i < GameInstance.Instance<MyGame>().LocalPlayers; i++) {
                SpawnPlayer();   // a new local player (Controller + State), arrived at once
            }
        }
    }
}
```
`DespawnPlayer(controller)` takes one out again.

### **4. Game State**
The **GameState** holds the state of the game a GameMode runs, for everyone to read: where its rules are (a phase, its timers) and their data (score...). The GameMode makes it when it starts and removes it when it ends; it is resolvable from the `ServiceLocator` (`GameState`) while it is here, and it is `GameState.Current`. Whatever reads the game binds to it as it comes and goes (`GameState.CurrentChanged`, raised on each device), so a reader up before it (a client's HUD, a menu before its GameMode starts) never has to wait for it or look for it. It holds state, not gameplay: whatever runs the rules writes it.

### **5. Network Play**
With Netcode for GameObjects in the project (`HAS_NETCODE`), the GameMode and its players support network sessions. `GameState`, `PlayerState` and `PlayerController` derive from `NetworkActor`, a `NetworkBehaviour`, so they carry replicated state (`NetworkVariable`s, RPCs); their prefabs are `NetworkObject`s registered with the `NetworkManager`.

A GameMode started while a session runs plays in it on the server, the session's authority (start the session before the GameMode; one started outside a session plays on this device alone). `LevelManager` starts no GameMode on a client: once a level has loaded there, its PlayerController tells the server the player has arrived.
*   **GameState:** the server spawns it; every peer receives it. It is `GameState.Current` once spawned, its state readable.
*   **Players:** a connecting player may be refused first (`PreLogin`, asked by the connection approval: return why, or null to let them in). Each player who joins gets their **PlayerState** (`Login`), which every peer has (`PlayerAccessor.OnlinePlayers`, `GetOnlinePlayer<T>(clientId)`), and their **PlayerController**, which only they and the server have. The one this device plays is its PlayerController's `State` (`StateChanged` says when it arrives).
*   **Talking to the game:** the player's device talks to the server through its PlayerController: RPCs from the owner raise events on the server's copy, which the GameMode subscribes to in `OnPlayerJoined`. Arrival goes this way too.
*   **Server hooks:** `PreLogin`, `Login`, `OnPlayerJoined`, `OnPlayerArrived` (spawn what they play with), `OnPlayerLeft` (their state goes by default; `KeepForReturn` keeps it until the GameMode ends, and an overridden `Login` gives a returning player theirs back with `Reconnect`), `OnSessionEnded`.

```csharp
public class ArenaMode : GameModeManager {
    protected override void OnPlayerArrived(PlayerController player) {
        SpawnAvatarFor((MyPlayerState)player.State);   // server only, like every player hook
    }
}
```

---

## 🛠️ Advanced Features

### **🔗 Cross-Scene References**
Unity does not natively allow referencing objects between different scenes in the inspector. This framework provides a **CrossSceneReference** system to bypass this limitation.

*   **Setup:** Add a `CrossSceneAnchor` component to the object you want to reference.
*   **Usage:** Mark your field in a script with the `[CrossSceneReference]` attribute.
*   **Resolution:** The **CrossSceneManager** automatically resolves these links via GUID when the scene loads.

**`CrossSceneRef<T>`** is the same link held as a value, for assets such as State Graph states: declare a `CrossSceneRef<Transform>` field and call `Resolve()` while the target's scene is loaded.
*   **Picking:** Pick the object in the field. It gets a `CrossSceneAnchor`, and its scene is saved with it when the scene has no other unsaved changes; otherwise the field asks you to save the scene.
*   **Closed scenes:** While the target's scene isn't open, the field shows the object's name and scene, read from the scene file, and flags a link whose anchor isn't saved there.


### **🎬 Level Streaming & Loading**

The framework provides an async scene loading system with built-in loading screen support.

#### **LevelManager**
The `LevelManager` orchestrates scene transitions and GameMode lifecycle:
```csharp
// Load a new level with loading screen
await GameInstance.Instance.LevelManager.LoadLevelAsync("GameplayScene");

// Check loading state
if (GameInstance.Instance.LevelManager.IsLoading) { /* ... */ }

// Name the GameMode it runs (none: the WorldConfig's for the scene)
await GameInstance.Instance.LevelManager.LoadLevelAsync("GameplayScene", arenaMode);

// A level loaded by something else (a network scene manager): hand it over, and its GameMode starts.
// Asking again for the running level restarts its GameMode (a fresh copy of the level).
GameInstance.Instance.LevelManager.ActivateLevel(loadedSceneName, arenaMode);
```

#### **LevelStreamer (Additive Addressable Scenes)**
`LevelStreamer` streams Addressable scenes in and out additively, on top of the loaded level. Each scene is an `AddressableSceneHandler` (in code, or listed in the World Config's level stream collection):
```csharp
var streamer = ServiceLocator.Resolve<LevelStreamer>();
var environment = new AddressableSceneHandler { sceneAddressable = environmentReference };

Scene scene = await streamer.LoadAddressableSceneAsync(environment);   // invalid Scene if it failed
if (environment.IsLoaded) { /* environment.Scene, environment.Status */ }

await streamer.UnloadAddressableSceneAsync(environment);
```
*   **Ordered per scene** - loads and unloads of one handler run one at a time, in the order asked; an unload during a load waits for it, then unloads
*   **Always completes** - failures are logged and return an invalid `Scene`; nothing is left half-loaded
*   **Cancellation and timeout** - `LoadAddressableSceneAsync(handler, token, timeoutSec)`; a load cut short is unloaded once it lands
*   **Light probes** are re-tetrahedralized after every load and unload
*   **Status follows Single-mode loads** - a scene taken by a Single load reads as `Unloaded`

#### **Loading Screen Implementations**
Two loading screen implementations are available:

| Class | UI System | Description |
| :--- | :--- | :--- |
| `LoadingStreamerDefault` | **UI Toolkit** | Creates UI at runtime - no prefabs/UXML required. Uses `RuntimeLoadingPanel`. |
| `LoadingStreamerCanvas` | **Canvas** | Legacy Canvas-based implementation for projects using uGUI. |

Both support:
*   **Async fade in/out** with configurable speed
*   **Task coalescing** - multiple callers can await the same fade operation
*   **Cancellation tokens** - caller cancellation doesn't affect other waiters
*   **ForceCancel()** - immediately cancel all pending operations

#### **Custom Loading Screens**
Extend `LoadingStreamer` to create custom loading screens:
```csharp
public class MyLoadingScreen : LoadingStreamer {
    protected override async Task StartLoadingAsync(CancellationToken token) {
        // Show your loading UI
    }

    protected override async Task StopLoadingAsync(CancellationToken token) {
        // Hide your loading UI
    }
}
```


### **🖼️ HUD & UI Widget System**

The framework provides a complete UI management system with widget caching, navigation stacks, and model-based data binding.

The game has one HUD, like its GameInstance: the **HUD** prefab set in the world settings is made once at boot, after the GameInstance has started (so what its components look up as they wake is registered), and kept for the whole game. It belongs to no GameMode or player. Whatever shows UI, such as the game's state machine or a presenter on the HUD, does so through the static API below; `HUD.Current` is the HUD itself.

#### **Basic Usage**
```csharp
// Show/Hide widgets
HUD.Show<GameplayHUD>();
HUD.Hide<GameplayHUD>();

// Get reference to active widget
var hud = HUD.Get<GameplayHUD>();

// Async variants (wait for animations)
await HUD.ShowAsync<GameplayHUD>();
await HUD.HideAsync<GameplayHUD>();
```

#### **Model-Based Widgets**
Pass data models to widgets for clean separation of concerns:
```csharp
// Define a model
public struct PlayerHUDModel {
    public float healthPercent;
    public int score;
}

// Show with model
HUD.Show<PlayerHUD, PlayerHUDModel>(new PlayerHUDModel {
    healthPercent = 0.8f,
    score = 1000
});

// Widget implementation
public class PlayerHUD : UIWidget<PlayerHUDModel> {
    protected override void OnSetup(PlayerHUDModel model) {
        healthBar.value = model.healthPercent;
        scoreText.text = model.score.ToString();
    }
}
```

#### **Navigation Stack**
Built-in stack-based navigation for menu flows:
```csharp
// Push screens onto stack
HUD.Push<SettingsMenu>();
HUD.Push<AudioSettings>();

// Go back one screen
HUD.Back();

// Return to root
HUD.PopToRoot();

// Query stack
int depth = HUD.StackCount();
HUD.ClearStack();
```

#### **UIWidget Lifecycle**
| Method | Description |
| :--- | :--- |
| `Show()` / `ShowAsync()` | Display the widget |
| `Hide()` / `HideAsync()` | Hide the widget |
| `Setup(model)` | Pass data to the widget (deferred if inactive) |
| `Refresh()` | Re-apply current model data |


###  🌐 Networking System

The network system is built on **Unity Netcode for GameObjects** with a layered architecture:

```
UNetcodeConnectionHandler (Main Entry Point)
  ├── SessionManager (Session lifecycle)
  ├── LANDiscoveryService (Local network discovery)
  ├── ConnectionApprovalValidator (Join validation)
  └── NetworkManager (Unity Netcode)
```

#### **1. Setup**

**Step 1: Create NetworkConfig asset**
*   Right-click > Create > MFramework/Config Object/Network Config
*   Configure settings (see table below)

**Step 2: Scene Setup**
*   Add a GameObject with `NetworkManager` component
*   Add `UNetcodeConnectionHandler` (or your custom subclass) to the **same GameObject**
*   In the Inspector:
    *   Assign your **NetworkConfig** asset
    *   Enable **LAN Support** checkbox if you need LAN discovery
    *   Set **Default Player Name** (fallback if PlayerPrefs not set)

**Step 3: Initialize at Runtime**
```csharp
// Option A: Let UNetcodeConnectionHandler use its serialized NetworkConfig
connectionHandler.Initialize(connectionHandler.networkConfig);

// Option B: Load config from Resources
var config = Resources.Load<NetworkConfig>("Network Config");
connectionHandler.Initialize(config);
```

> [!IMPORTANT]
> Services are only available **after** `Initialize()` is called. Call `Shutdown()` when done (e.g., OnApplicationQuit).

**Bootstrap Pattern (Recommended):**
```csharp
public class NetworkBootstrap : MonoBehaviour {
    [SerializeField] private NetworkConfig networkConfig;
    [SerializeField] private UNetcodeConnectionHandler connectionHandler;

    private void Start() {
        // Auto-find if not assigned
        networkConfig ??= Resources.Load<NetworkConfig>("Network Config");
        connectionHandler ??= FindObjectOfType<UNetcodeConnectionHandler>();

        connectionHandler.Initialize(networkConfig);
    }

    private void OnApplicationQuit() {
        connectionHandler?.Shutdown();
    }
}
```

#### **2. Network Configuration**

| Field | Default | Description |
| :--- | :--- | :--- |
| `protocolVersion` | 1 | Increment for breaking network changes |
| `discoveryPort` | 47777 | UDP port for LAN discovery |
| `discoveryTimeout` | 5f | Scan duration in seconds |
| `broadcastInterval` | 1f | Broadcast frequency in seconds |
| `sessionStaleTimeout` | 3f | Session timeout threshold |
| `maxConnectPayload` | 256 | Max connection data size in bytes |
| `connectionTimeout` | 10f | Connection attempt timeout |
| `defaultMaxPlayers` | 4 | Default session capacity |

#### **3. Service Access**
After `Initialize()`, services are available via ServiceLocator:
```csharp
var networkService = ServiceLocator.Resolve<INetworkService>();
var sessionManager = ServiceLocator.Resolve<ISessionManager>();

// Only available if LAN Support is enabled in Inspector
var lanDiscovery = ServiceLocator.Resolve<ILANDiscoveryService>();
```

#### **Async API Summary**

The network system provides both **async** (recommended) and **sync** (fire-and-forget) APIs:

| Method | Returns | Description |
| :--- | :--- | :--- |
| `HostSessionAsync()` | `Task<ConnectionStatus>` | Waits until hosting starts or fails |
| `JoinSessionAsync()` | `Task<ConnectionStatus>` | Waits until connected or rejected |
| `LeaveSessionAsync()` | `Task` | Waits until fully disconnected |
| `ScanAsync()` | `IAsyncEnumerable<DiscoveryEvent>` | Yields discovery events as they occur |
| `FindSessionAsync()` | `Task<DiscoveredSession>` | Finds first session matching predicate |

All async methods support `CancellationToken` for timeout/cancellation.

#### **4. Hosting a Session**
```csharp
var networkService = ServiceLocator.Resolve<INetworkService>();

var settings = new SessionSettings {
    sessionName = "My Game Session",
    maxPlayers = 4,
    password = null,
    mapIndex = 0
};

// Add custom metadata (available in LAN discovery)
settings.SetCustomData("gameMode", "TeamDeathmatch");
settings.SetCustomData("mapName", "Arena");

// Await until hosting starts or fails
var status = await networkService.HostSessionAsync(settings);

if (status == ConnectionStatus.Hosting) {
    Debug.Log($"Hosting: {networkService.CurrentSession.SessionName}");
    LoadGameScene();
} else {
    Debug.LogError($"Failed to host: {status.ToMessage()}");
}
```

#### **5. Joining a Session**
```csharp
var networkService = ServiceLocator.Resolve<INetworkService>();
var cts = new CancellationTokenSource();

// Join by IP address
var status = await networkService.JoinSessionAsync(
    address: "192.168.1.100",
    port: 7777,
    password: null,
    cts.Token
);

// Or join a discovered session (from LAN scan)
var status = await networkService.JoinSessionAsync(
    session,
    password: null,
    cts.Token
);

// Handle result
switch (status) {
    case ConnectionStatus.Connected:
        Debug.Log("Successfully joined!");
        LoadGameScene();
        break;
    case ConnectionStatus.ServerFull:
        ShowError("Server is full");
        break;
    case ConnectionStatus.IncorrectPassword:
        ShowError("Wrong password");
        break;
    case ConnectionStatus.Timeout:
        ShowError("Connection timed out");
        break;
    default:
        ShowError($"Failed: {status.ToMessage()}");
        break;
}

// Cancel connection attempt from UI button
public void OnCancelClicked() => cts.Cancel();
```

#### **6. Leaving a Session**
```csharp
// Wait until fully disconnected
await networkService.LeaveSessionAsync();
LoadMainMenu();

// Full shutdown (unregisters services, call on app quit)
connectionHandler.Shutdown();
```

#### **7. LAN Discovery & Matchmaking**

> [!NOTE]
> LAN Discovery is only available if **LAN Support** is enabled in the Inspector.

The LAN Discovery system uses an **async enumerable pattern** for clean, modern C# code.

**Session Browser (scan with timeout):**
```csharp
var lanDiscovery = ServiceLocator.Resolve<ILANDiscoveryService>();
var cts = new CancellationTokenSource();

try {
    await foreach (var evt in lanDiscovery.ScanAsync(
        timeout: TimeSpan.FromSeconds(10),
        cancellationToken: cts.Token)) {

        switch (evt.Type) {
            case DiscoveryEventType.ScanStarted:
                // Show loading indicator
                break;
            case DiscoveryEventType.Discovered:
                AddToUI(evt.Session);
                break;
            case DiscoveryEventType.Updated:
                UpdateInUI(evt.Session);
                break;
            case DiscoveryEventType.Lost:
                RemoveFromUI(evt.Session);
                break;
            case DiscoveryEventType.ScanComplete:
                // Hide loading, enable refresh button
                break;
        }
    }
}
catch (OperationCanceledException) {
    // User cancelled or left screen
}

// Access current sessions anytime during scan
var sessions = lanDiscovery.DiscoveredSessions;
```

**Quick Join / Matchmaking:**
```csharp
// Find first available session matching criteria
var session = await lanDiscovery.FindSessionAsync(
    predicate: s => !s.IsFull && !s.HasPassword && s.IsCompatible(protocolVersion),
    timeout: TimeSpan.FromSeconds(15),
    cancellationToken: cts.Token
);

if (session != null) {
    // Use async join for clean flow
    var status = await networkService.JoinSessionAsync(session, cancellationToken: cts.Token);
    if (status == ConnectionStatus.Connected) {
        LoadGameScene();
    }
}
else {
    // No session found - offer to host
}
```

**Continuous Scanning (no timeout):**
```csharp
// Scan indefinitely until cancelled
await foreach (var evt in lanDiscovery.ScanAsync(timeout: null, cancellationToken: cts.Token)) {
    RefreshUI(lanDiscovery.DiscoveredSessions);
}
```

**DiscoveryEvent Types:**
| Type | Description |
| :--- | :--- |
| `ScanStarted` | Scan has begun. Session is null. |
| `Discovered` | New session found on network. |
| `Updated` | Existing session data changed (player count, etc.). |
| `Lost` | Session stopped responding and was removed. |
| `ScanComplete` | Scan finished (timeout reached). Session is null. |

**Key Behaviors:**
- Sessions are **cleared automatically** when `ScanAsync()` starts
- `DiscoveredSessions` list is updated **before** each event is yielded
- Scan runs until **timeout** or **cancellation** (whichever comes first)
- Pass `timeout: null` for indefinite scanning

#### **8. Connection Status Codes**
| Status | Meaning |
| :--- | :--- |
| `Disconnected` | Not connected |
| `Connecting` | Connection in progress |
| `Connected` | Successfully joined as client |
| `Hosting` | Running as server/host |
| `ServerFull` | Session has reached `maxPlayers` |
| `IncorrectPassword` | Wrong or missing password |
| `ProtocolMismatch` | Client/server version mismatch |
| `InvalidPlayerName` | Player name empty or too long |
| `Timeout` | Connection attempt timed out |
| `Banned` | Client is banned from session |
| `RefusedByGame` | The GameMode's `PreLogin` refused them (its reason is sent to the client) |

**Helper methods:**
```csharp
status.IsConnected();   // true if Connected or Hosting
status.IsRejection();   // true if rejection reason (ServerFull, etc.)
status.ToMessage();     // User-friendly error message
```

#### **9. Custom Connection Handler**
Extend `UNetcodeConnectionHandler` to customize behavior:
```csharp
public class MyConnectionHandler : UNetcodeConnectionHandler {
    [Header("Game Settings")]
    [SerializeField] private int defaultCharacter = 0;

    // --- Factory methods (return custom implementations) ---
    protected override SessionManager CreateSessionManager(NetworkConfig config) {
        return new MySessionManager(config);
    }

    protected override LANDiscoveryService CreateLANDiscoveryService(
        NetworkConfig config, ISessionManager sessionManager) {
        return new MyLANDiscoveryService(config, sessionManager, GetTransportPort);
    }

    // --- Server-side callbacks ---
    protected override void OnServerStartedCustom() {
        Debug.Log("Server ready for connections");
    }

    protected override void OnClientJoined(ulong clientId) {
        var payload = GetClientPayload(clientId);
        Debug.Log($"Player {payload.playerName} joined");
    }

    protected override void OnClientLeft(ulong clientId) {
        Debug.Log($"Client {clientId} disconnected");
    }

    // --- Client-side callbacks ---
    protected override void OnLocalClientConnected() {
        Debug.Log("Connected to server!");
        // Load game scene, show lobby UI, etc.
    }

    protected override void OnLocalClientDisconnected() {
        Debug.Log("Disconnected from server");
        // Return to main menu, show reconnect dialog, etc.
    }

    // --- Validation callbacks ---
    protected override void OnConnectionApproved(ulong clientId, ConnectionPayload payload) {
        var customData = payload.GetCustomData<MyJoinData>();
        // Setup player based on custom data
    }

    protected override void OnConnectionRejected(ulong clientId, ConnectionStatus reason, ConnectionPayload payload) {
        Debug.LogWarning($"Connection rejected: {reason.ToMessage()}");
    }

    // --- Spawn customization ---
    protected override void ConfigurePlayerSpawn(
        NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response,
        ConnectionPayload payload) {

        base.ConfigurePlayerSpawn(request, response, payload);

        var customData = payload.GetCustomData<MyJoinData>();
        if (customData != null) {
            response.Position = GetTeamSpawnPoint(customData.teamIndex);
        }
    }
}
```

#### **10. Connection Payload (Custom Join Data)**
Send custom data when connecting:
```csharp
[Serializable]
public class MyJoinData {
    public int selectedCharacter;
    public string selectedSkin;
    public int teamIndex;
}

public class MyConnectionHandler : UNetcodeConnectionHandler {
    [SerializeField] private int defaultCharacter = 0;
    [SerializeField] private string defaultSkin = "default";

    // Client: Send custom data when joining
    protected override ConnectionPayload CreateClientPayload(string password) {
        var payload = base.CreateClientPayload(password);
        payload.SetCustomData(new MyJoinData {
            selectedCharacter = defaultCharacter,
            selectedSkin = defaultSkin,
            teamIndex = 0
        });
        return payload;
    }

    // Server: Read custom data on client join
    protected override void OnClientJoined(ulong clientId) {
        base.OnClientJoined(clientId);

        var payload = GetClientPayload(clientId);
        var joinData = payload?.GetCustomData<MyJoinData>();

        if (joinData != null) {
            Debug.Log($"Client {clientId} selected character {joinData.selectedCharacter}");
            // Spawn their character, assign team, etc.
        }
    }
}
```

#### **11. Custom Session & Validation**
Extend session management for game-specific logic:
```csharp
// Custom session info with game-specific properties
public class MySessionInfo : SessionInfo {
    public string GameMode { get; private set; }
    public string MapName { get; private set; }

    public MySessionInfo(SessionSettings settings, int protocolVersion)
        : base(settings, protocolVersion) { }

    protected override void OnCreated(SessionSettings settings) {
        GameMode = settings.GetCustomData("gameMode", "Deathmatch");
        MapName = settings.GetCustomData("mapName", "Default");
    }
}

// Custom session manager with validation
public class MySessionManager : SessionManager {
    public MySessionManager(NetworkConfig config) : base(config) { }

    protected override SessionInfo CreateSessionInfo(SessionSettings settings, int protocolVersion) {
        return new MySessionInfo(settings, protocolVersion);
    }

    protected override bool ValidateCustom(ConnectionPayload payload, out ConnectionStatus rejectionReason) {
        rejectionReason = ConnectionStatus.Success;

        var joinData = payload.GetCustomData<MyJoinData>();
        if (joinData != null) {
            // Example: Validate character selection
            if (joinData.selectedCharacter < 0 || joinData.selectedCharacter > 10) {
                rejectionReason = ConnectionStatus.GenericFailure;
                return false;
            }
        }

        return true;
    }
}

// Register in your connection handler
public class MyConnectionHandler : UNetcodeConnectionHandler {
    protected override SessionManager CreateSessionManager(NetworkConfig config) {
        return new MySessionManager(config);
    }
}
```

#### **12. Custom LAN Discovery Data**
Broadcast game-specific data for session browser:
```csharp
[Serializable]
public class MyDiscoveryData {
    public string gameMode;
    public string mapName;
    public bool isRanked;
}

public class MyLANDiscoveryService : LANDiscoveryService {
    public MyLANDiscoveryService(NetworkConfig config, ISessionManager sessionManager, Func<ushort> getTransportPort)
        : base(config, sessionManager, getTransportPort) { }

    // Server: Add custom data to broadcast
    protected override DiscoveryResponseData CreateResponseData(SessionInfo session) {
        var response = base.CreateResponseData(session);

        if (session is MySessionInfo mySession) {
            response.SetCustomData(new MyDiscoveryData {
                gameMode = mySession.GameMode,
                mapName = mySession.MapName,
                isRanked = false
            });
        }

        return response;
    }

    // Client: Parse custom data when session discovered
    protected override void OnSessionDiscoveredInternal(DiscoveredSession session, DiscoveryResponseData response) {
        var customData = response.GetCustomData<MyDiscoveryData>();
        if (customData != null) {
            session.SetMetadata("gameMode", customData.gameMode);
            session.SetMetadata("mapName", customData.mapName);
            session.SetMetadata("isRanked", customData.isRanked);
        }
    }
}
```


### 💾 Save System

The **Majingari Save System** provides a high-performance, asynchronous, and modular way to handle persistent game data. It is inspired by Unreal Engine’s `SaveGame` architecture but enhanced with a multi-slot management system and flexible serialization.

#### **1. Core Concepts**
The system is built on four primary pillars:
*   **SaveData:** The base class for any data you want to persist. It includes built-in versioning and a "dirty" flag system to optimize save operations.
*   **SaveDataService:** The central engine that handles asynchronous file I/O and manages the lifecycle of your saves.
*   **SaveSlot:** Metadata containers that track information like `totalPlayTime`, `lastSaveTime`, and custom display names for each save file.
*   **ISaveListener:** An interface for systems (like an Inventory or Quest manager) to subscribe to bulk save operations, ensuring all data is synchronized at once.

#### **2. Supported Serializers**
You can choose the serialization format that best fits your project's needs:
| Format | Class | Description |
| :--- | :--- | :--- |
| **Binary** | `BinarySaveSerializer` | Compact, fast, and secure; ideal for production. |
| **JSON** | `JsonSaveSerializer` | Human-readable; perfect for debugging and modding. |
| **Compressed** | `CompressedJsonSaveSerializer` | JSON convenience with GZip compression for smaller file sizes. |

#### **3. Usage Guide**

##### **Defining Save Data**
Create a class that inherits from `SaveData` and define your serializable fields.
```csharp
[Serializable]
public class PlayerProfileData : SaveData {
    public override string FileName => "PlayerProfile";
    public string playerName;
    public int currentLevel;
}
```

##### **Initializing the Service**
Initialize the service via your `GameInstance` or a bootstrap script.
```csharp
// Setup with 3 save slots and JSON serialization
var service = new SaveDataService(slotCount: 3, serializer: new JsonSaveSerializer());
await service.InitializeAsync();

// Select the first slot
service.SetCurrentSlot(0); 
```

##### **Saving and Loading**
All operations are asynchronous to prevent frame stutters during disk I/O.
```csharp
// Saving
var myData = new PlayerProfileData { playerName = "Hero", currentLevel = 10 };
await service.SaveAsync(myData);

// Loading
var loadedData = await service.LoadAsync<PlayerProfileData>("PlayerProfile");
```

> [!TIP]
> Use `service.UpdateAllAsync()` to trigger a save on all registered `ISaveListener` objects. This is perfect for "Checkpoints" or auto-save triggers.


### **🌍 Localization (Legacy)**

> **⚠️ Deprecated:** These TextMeshPro-based localizers are for legacy Canvas/uGUI projects only.
> For UI Toolkit projects, use the localization features in **Majinfwork UI Toolkit Extension** (`com.majingari.ui`) with Unity Localization package instead.

| Component | Description |
| :--- | :--- |
| `LocalizerBasicText` | Localizes **TextMeshPro** text and fonts |
| `LocalizerFontText` | Font-only localization for text components |
| `LocalizerInputField` | Localizes input field placeholders |
| `LocalizerValueText` | Localizes text with dynamic value substitution |
| `LocalizationDropdown` | Pre-built dropdown for language switching at runtime |

**For new projects using UI Toolkit:**
- Static text: Use UXML `@Table/Key` syntax (most performant)
- Dynamic text: Use `LabelRef`, `ButtonRef`, etc. with `InitializeLocalization()` + `Arguments`


### 📦 Utilities

#### **TickSignal**
A custom ticking system that integrates with Unity's PlayerLoop for decoupled updates:
```csharp
public class MyComponent : MonoBehaviour, ITickObject {
    void OnEnable() => this.RegisterTick();
    void OnDisable() => this.UnregisterTick();

    public void Tick() {
        // Called every frame, independent of MonoBehaviour
    }
}

// Also supports fixed tick
public class PhysicsComponent : MonoBehaviour, IFixedTickObject {
    public void FixedTick() {
        // Called every fixed update
    }
}
```

#### **Object Pooling**
Three pooling implementations for different use cases:

| Class | Use Case | Example |
| :--- | :--- | :--- |
| `PoolByReference` | Prefab pooling with extension methods | `prefab.InstantiatePoolRef()` |
| `PoolByUnityObject<T>` | Manual pool for Unity objects | Custom capacity/callbacks |
| `PoolByObject<T>` | Generic C# object pooling | Non-Unity classes |

**PoolByReference** (most common):
```csharp
// Spawn from pool (uses prefab as key)
prefab.InstantiatePoolRef(position, rotation, out Transform instance);

// Return to pool
instance.ReleasePoolRef(prefab);
```

#### **PhysxExtension**
Non-allocating physics helpers with pre-allocated buffers:
```csharp
// Non-allocating overlap (reuses internal buffer)
List<Collider> results = new();
PhysxExtension.OverlapSphere(ref results, position, radius, layerMask);

// Obstruction check with optional destructible support
bool blocked = PhysxExtension.IsObstructed(from, to, layerMask, maxDistance);
```

---

## 📜 License
This project is licensed under the **MIT License**.

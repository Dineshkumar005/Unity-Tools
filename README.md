# Unity Tools

> [!WARNING]
> **This project is in ALPHA.**
> APIs may change or break without notice, features may be incomplete or unstable, and bugs are expected.
> Not recommended for production use. Use at your own risk.

![Status](https://img.shields.io/badge/status-beta-yellow)
![Unity](https://img.shields.io/badge/unity-6.3%2B-black)
![Beta](https://img.shields.io/badge/beta-purple)
![State Machine](https://img.shields.io/badge/state--machine-framework-red)
![Input System](https://img.shields.io/badge/input--system-new-blue)
![Event System](https://img.shields.io/badge/event--channels-messaging-green)
![Save System](https://img.shields.io/badge/save--system-persistence-yellow)
![UI Tools](https://img.shields.io/badge/ui-components-cyan)
![Object Pooling](https://img.shields.io/badge/object--pooling-performance-purple)
![AI Utilities](https://img.shields.io/badge/ai-systems-orange)
![Editor Tools](https://img.shields.io/badge/editor--tools-productivity-pink)
![License](https://img.shields.io/badge/license-personal%20use-orange)

Collection of reusable runtime and editor tools for Unity projects.

> A modular toolkit focused on common gameplay systems and editor productivity.

---

## Project Status

This project is currently in **Beta**.

APIs and systems are still evolving and may change.
Some features may be incomplete or unstable.
Use in production projects at your own discretion.

---

## Highlights

- Modular utility library (`Dk_Utils`) providing common gameplay systems.
- Strong focus on **state machines, input, and decoupled architecture**.
- Editor helpers and custom inspectors to improve workflow.
- Designed for modern Unity and the new Input System.

---

## Systems Included

The main toolkit lives in: `Assets/ThirdParty/Dk_Utils/`

Included systems:

### Runtime

- **State Machine Framework**  
  Runtime state machines with transitions, blackboards and editor support.

- **Event Channels / Messaging**  
  Decoupled event system for game-wide communication.

- **Input System Helpers**  
  Wrappers and utilities around Unity’s new Input System.

- **Save System**  
  Basic persistence utilities and examples.

- **Quest / Task / Stats Systems**  
  Gameplay progression systems with controllers and modifiers.

- **Object Pooling**  
  Reusable pooling utilities for performance.

- **AI Utilities**  
  Sensors and behaviour utilities for AI agents.

- **Scene Management**  
  Scene loading and management helpers.

- **UI Components**  
  Dialogs, progress bars, page managers and UI utilities.

---

## Unity Version

Developed using Unity **6000.3.5f1**.  
Other recent Unity versions should work but are not officially tested.

---

## Installation

You can install these packages via the Unity Package Manager using Git URLs.

1. Open **Window > Package Manager** in Unity.
2. Click the **+** button in the top left and select **Add package from git URL...**
3. Paste the URL for the package you want to install and click **Add**.

### Package Links

Copy the URL for the package you want to install into Unity's "Add package from git URL..." field.

> Install the core package first. Some packages also depend on Events or other packages, so add those as needed.

**DK Utils - Core (Required)**
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils
```

**Audio Tools** (depends on Core + Events)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.audiotools
```

**Events** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.events
```

**Input System** (depends on Core + Events)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.inputsystem
```

**Inventory** (depends on Core + Object Pooling)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.inventory
```

**Object Pooling** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.objectpooling
```

**Quests** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.quests
```

**Save System** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.saves
```

**Scene Management** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.scenemanagement
```

**State Machine** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.statemachine
```

**Stat System** (depends on Core)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.statsystem
```

**UGUI** (depends on Core + Events)
```text
https://github.com/Dineshkumar005/Unity-Tools.git?path=Packages/com.dk.utils.ugui
```





## License

See [LICENSE.md](LICENSE.md)

This project is **free for personal and educational use only**.  
Commercial use, redistribution, or resale is not permitted without permission.

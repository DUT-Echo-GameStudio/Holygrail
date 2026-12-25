---
name: qframework-unity
description: QFramework + Unity 开发规范与经验，适用于设计或修改 QFramework 架构、Model/System/Command/Utility、ViewController/CodeGenKit、BindableProperty/EasyEvent、ActionKit/AudioKit/FSMKit 等任务；强调渐进式独立游戏架构、优先复用官方工具包、少造重复轮子和明确修改边界。
whenToUse: 当任务涉及 QFramework、Unity 项目架构、CodeGenKit 绑定、QFramework Toolkits，或正在 Holygrail 工程中开发时使用。
---

# QFramework Unity 开发指南

本 skill 是 QFramework + Unity 项目的通用工作方法。**用户当前要求 > 当前仓库的 `AGENT.md`/`AGENTS.md` > 本 skill。**

如果工作区存在 `AGENT.md`（例如 `Holygrail/AGENT.md`），动手前先读它；项目特定的命名空间、目录、场景生成方式、测试入口和不可改资产以项目文件为准。

## 1. 架构原则：最多做到独立游戏架构

按渐进式架构图，项目上限是**独立游戏架构**，不是企业级架构。

| 档位 | 内容 |
| --- | --- |
| 原型架构 | `BindableProperty` / `EasyEvent` / `Global` / `ViewController` / FSM |
| 独立游戏架构 | 原型架构 + `Model` / `System` / `Command` / `Utility` |
| 企业级架构 | 独立游戏架构 + `Query` + 接口化的 Model/System/Utility |

- 不默认引入 `Query`。需要组合读取时，放在 System 的方法里，或让 Controller 直接读 Model。
- 不要为每个小模块都先造接口、抽象类、工厂、事件总线。**能直写就直写**，等真正出现复用、替换或测试隔离需求再抽象。
- 新功能先判断：
  - 只是单个视图的临时状态：留在视图字段。
  - 共享数据：Model。
  - 跨视图共享规则/流程：System。
  - 修改共享状态：Command。
  - 第三方库、存储、音频加载等基础设施：Utility。
- 允许原型阶段灵活使用普通 C#/Unity 代码；稳定后再逐步提升到 QFramework 分层。
- 一个项目只有一个 Architecture 入口；它只注册模块，不承载玩法逻辑。
- **不要默认新增 `Game.cs` / `GameManager` 之类总控**。职责拆到 Model/System、专门 Controller 和 Utility。

## 2. 分层职责

- `ViewController` / `IController`：接收输入、绑定显示、读 Model/System、监听 Event、发 Command。不要直接写共享业务数据。
- `Command`：修改状态。命令不保存调用间状态，不做表现逻辑，不引用 Unity 组件。
- `System`：跨多个视图共享的规则和过程；不引用 Controller/UI。
- `Model`：存状态、只读查询、`BindableProperty`。不要引用 Controller/UI。
- `Utility`：封装基础设施和第三方 API；不放玩法规则。
- 普通 `MonoBehaviour`：处理自身对象的本地行为；需要架构能力时再用 `IController` 或 `Global.Interface`，不是每个组件都必须变成 Controller。
- 上层可以获取下层；下层不能获取上层。下层通知上层用 Event 或 BindableProperty。
- 订阅时负责注销：`RegisterWithInitValue(...).UnRegisterWhenGameObjectDestroyed(gameObject)` 等。
- 轻量单对象通知可用 `EasyEvent`；跨模块标准化事件用架构事件。
- 不用静态事件、自建 Service Locator、`Manager of Manager` 或万能 Singleton。
- 状态机用 FSMKit 或简单分支；不要用互相关联的一堆 bool。

## 3. 代码和文件规则

- **HolyGrail Utility 命名约定**适用于项目自有工具类型。QFramework 架构 Utility 统一以 `Utility` 结尾，实现 `IUtility`，由 `Global` 通过 `RegisterUtility` 注册，调用方通过 `this.GetUtility<T>()` 或 `Global.Interface.GetUtility<T>()` 获取。
- 名称未以 `Utility` 结尾的工具归为自定义工具。可放在 `Assets/Scripts/Utility/`，按需作为普通 C# 类使用，或作为 `MonoBehaviour` 挂载并通过 Inspector 或组件引用接入。目录名只用于归档。
- `FloatingTextUtility`、`BehaviourTreeUtility` 属于架构 Utility，`InteractArea`、`EntityInfoDisplay` 属于自定义挂载组件。QFramework 官方示例和第三方代码沿用各自的命名。

- 自洽命名，遵循项目现有命名空间和目录；不要为“统一”重命名已有文件。
- **MonoBehaviour 的类名必须与文件名一致，一个文件只放一个 MonoBehaviour**。Fungus 自定义 Command 也一样；否则打包后可能出现脚本缺失或 player 启动崩溃。
- 视图逻辑放在 `Xxx.cs`；`Xxx.Designer.cs` 只放 Bind/OtherBinds 生成的字段，不写业务逻辑。
- 改绑定时优先用 CodeGenKit；手工同步时同时核对场景中的 `Bind`/`OtherBinds` 和 Designer 字段。
- 避免每帧 `FindObjectsOfType`、`GameObject.Find`、字符串查找；用 Bind/OtherBinds、事件驱动和局部查询。
- `Update` 里不要做全局扫描、频繁分配或 `GetComponent`；高频交互用预分配数组、LayerMask 和 `Vector3` 计算。
- 移动/重命名文件时带上 `.meta`，不要让 GUID 引用丢失。
- 注释只写原因，不写复述代码的注释，不做无意义的格式改动。
- 不为未来“可能会用”提前造接口或扩展点。

## 4. 少造重复轮子：QF Toolkits 优先

**遇到下列需求，先查 QFramework 自带工具包再写代码。**

| 需求 | 优先工具 | 不要自造 |
| --- | --- | --- |
| 延时、序列、并行、条件、重复、补间 | ActionKit | TimerManager、延时协程管理器、tween 序列器 |
| 音效、音乐、人声、音量、开关 | AudioKit | AudioManager、AudioSource 池 |
| 状态机 | FSMKit | 一堆 bool + switch |
| 动态加载/卸载资源 | ResKit | ResourceManager |
| 新界面/面板管理 | UIKit（合适时） | UIManager |
| 频繁创建销毁 | PoolKit | 自定义对象池 |
| 配置表 | TableKit | CSV/JSON 表工具 |
| 视图绑定 | CodeGenKit | 手写 `Transform.Find` 链 |
| 事件 | EasyEvent / 架构 Event | 静态事件总线 |

### ActionKit

```csharp
ActionKit.Sequence()
    .Delay(0.25f)
    .Callback(() => { /* ... */ })
    .Start(this, () => { /* 完成 */ });

ActionKit.Repeat()
    .Condition(() => Input.GetKeyDown(KeyCode.Space))
    .Callback(() => { /* ... */ })
    .Start(this);
```

- 用 `Start(this)` 跟随宿主生命周期；跨对象全局钩子用 `ActionKit.OnUpdate.Register(...).UnRegisterWhenGameObjectDestroyed(gameObject)`。
- 可直接同时执行的小逻辑不要包成 Action；引擎特定协程仍可用协程，但不要另造调度器。
- `ActionKitFSM` 是旧 API；状态机使用 FSMKit。

### AudioKit

```csharp
AudioKit.PlaySound("...");
AudioKit.PlayMusic("...");
AudioKit.PlayVoice("...");
AudioKit.Settings.IsSoundOn.Value = true;
```

- 不要新建全局 AudioManager 或每个场景一套音频单例。
- 若工程使用 ResKit 自动初始化，不要随意替换 `AudioLoaderPool`。需要特殊加载时再自定义 `IAudioLoader`，封装在 Utility/启动配置里。
- 音频音量、开关用 `AudioKit.Settings` 的 BindableProperty 绑定 UI。

### FSMKit

```csharp
private readonly FSM<PlayerState> mFsm = new FSM<PlayerState>();

mFsm.State(PlayerState.Idle)
    .OnEnter(() => { /* ... */ })
    .OnExit(() => { /* ... */ });

mFsm.StartState(PlayerState.Idle);

private void Update() => mFsm.Update();
private void OnDestroy() => mFsm.Clear();
```

- 状态少且转移简单时可以不用 FSMKit；状态和转换一多就用它，不要扩展成一堆 bool。
- 状态逻辑复杂时用 `AbstractState<TState, THost>` 类模式。
- 对话流程仍交给 Fungus Flowchart，不要用 FSMKit 重写对话系统。

### 其他

- ResKit：`ResLoader.Allocate()` 回收自己分配的对象。
- CodeGenKit：`ViewController` + `Bind` + `OtherBinds`；字段由场景绑定生成。
- UIKit：新面板流程可用；不要为了统一而迁移现有常驻 HUD。
- PoolKit / TableKit / GridKit / LocaleKit / LogKit：有对应需求时先查工具包。
- 自带工具不满足时，用最小自定义封装放在 `Utility/` 或独立小类里；不要动框架源码。

## 5. CodeGenKit / 交互 / 对话

- ViewController 只负责表现和交互；`Bind` 绑子节点，`OtherBinds` 绑外部引用。
- 交互对象优先用接口 + 局部物理查询，不要遍历全部 NPC：
  - 用 `IInteractable` 这类契约，接口放 `Interface/`。
  - Player 侧用 `InteractComponent`，`Physics.OverlapSphereNonAlloc` 查 Interactable 层，按水平距离选最近对象。
  - 如果玩法要求限制高度，用玩家脚底和目标碰撞体底部（`collider.bounds.min.y`）比较，而不是角色中心点；避免玩家在上层/楼梯上仍能隔空交互。
- 对话：
  - 用 Fungus Flowchart 管理分支；自定义 `Fungus.Command` 时一文件一个类。
  - 对话 UI 用 Utility 封装；若项目决定保留 Fungus 默认 UI，只做字体替换，不擅自改视觉。
  - `Flowchart.ExecuteBlock(string)` 没有返回值；按 Block 名调用前先用 `FindBlock`。
  - `UnityEngine.Menu` 与 `Fungus.Menu` 同时引入时可能冲突，必要时写全命名空间。
- QFramework 与 Fungus 同时存在时，注意重复的 `.lua` ScriptedImporter：
  - `Fungus.EditorUtils.LuaScriptedImporter` 与 `QFramework.LuaImporter` 同时注册会导致 Unity 每次启动报 `Multiple scripted importers are targeting the extension 'lua'`。
  - 保留一个即可；`.lua` 仍作为 `TextAsset` 导入。删除/修改前先确认用户意图，并确认另一个 importer 仍在。

## 6. 修改边界

- 第三方源码（`Assets/QFramework/**`、`Assets/Fungus/**` 等）默认只读；不要为业务改插件核心，也不要把业务代码塞进 Examples。确需修改时说明原因并得到用户明确许可。
- 不新增第三方包、asmdef 或全局单例，除非任务要求。
- 有项目级 `AGENT.md` 时，资产路径、场景生成方式、目录命名、测试入口、UI/角色视觉约定都以它为准。
- 场景/Prefab 若由 Builder 生成，要改 Builder 并重建，不要只手改场景；移动资源要同步路径常量和引用。
- 不无故修改现有对象名、层级、资源路径、GUID 引用和 UI/剧情内容。
- 只做任务范围内的改动；不顺手大重构、格式化、重命名或做“架构优化”。
- 不修改测试来掩盖失败；先修根因，再验证。
- 如需突破本 skill 的架构上限（引入 Query、大量接口化、改框架源码），先解释理由，不要自行决定。

## 7. 验证与查资料

- 改动运行时逻辑或场景生成后：编译 → 构建 → 运行仓库已有的自动测试/回归场景；不要把未执行的验证说成已通过。
- 查 API 顺序：当前安装的 QFramework 源码和 Examples → 当前项目用法 → 旧版文档笔记。文档可能落后，以安装版本的源码和编译结果为准。
- 常用例子位置：`Assets/QFramework/Framework/Examples/`；工具包源码在 `Assets/QFramework/Toolkits/`。
- 若仓库有自动测试命令/脚本，优先使用仓库提供的入口；不要创建另一个验证体系。

## 8. 常见坑

- **MonoBehaviour 类名 ≠ 文件名**：打包后可能报脚本引用丢失或 level 文件损坏。
- **两个 Fungus Command 放在同一文件**：曾导致 player 启动损坏；必须一文件一个 MonoBehaviour/Command。
- **物理范围查询没有高度限制**：`OverlapSphere` 是球形的，会命中上下层目标；范围规则要显式检查高度和水平距离。
- **用角色中心点比较高度**：胶囊等角色中心高于脚底，楼梯上仍可能被误判；用脚底/碰撞体底部。
- **QFramework/Fungus Lua importer 冲突**：Unity 每次启动都会报错且所有 `.lua` importer 被拒绝；只保留一个。
- **不要为了编译通过而保留旧文件引用**：移动/删除脚本后如出现短暂 `CS2001`，刷新并确认最终编译/构建结果。

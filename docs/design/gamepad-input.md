# 手柄输入支持（Living Doc）

> 状态：**关卡路径已落地**（2026-12-05 验收通过）；**主菜单输入源已落地**（2026-12-15）；
> **输入提示组件重构 + 主菜单提示已落地**（2026-12-17，待真机验收）。
> 剩余项见「后续」一节。
> 决策日志：`✅ 已定` / `🔶 建议（待确认）` / `❓ 待定`。
> 最后更新：2026-12-17

## todo list

- [x] input hint in level HUD
- [x] switch between mouse / keyboard / gamepad
- [x] move cursor with gamepad
  - [x] 输入映射代码化（`InputActions` / `InputMapInstaller` / autoload `InputMapDriver`）
  - [x] 光标域建模（`CursorLocation` / `CursorPolicy` / `CursorState` / `CursorNavigator` / `CursorFeel`）
  - [x] 相对定位适配层（`GridGamepadInputListener`）
  - [x] 场景接线 + 初始光标位置（网格中心）
  - [x] 光标策略下发（`IHumbleGrid.SetCursorPolicy`）
  - [x] 意图合流（`HumbleGrid.GridInputEmitted`）
  - [x] 输入闸门（`GridSession.AcceptsInput`）
  - [x] 手动验收
- [x] main menu 多设备输入源
  - [x] ScrollMenu 纯域搬到 `SnekGameDevKit`、Godot 胶水搬到 app
  - [x] `menu_up` / `menu_down` / `menu_confirm` action
  - [x] `ScrollMenuInputMapper` 改走 action；摇杆走 `AxisEdge`（修掉一次推杆滚多格）
  - [x] `ScrollMenuInput` / `ScrollMenuEffect` / `ItemAction` 收紧为 closed
- [x] main menu input hint
  - [x] `InputHint` 改成 closed DU（`Glyph` / `KeyCap`）
  - [x] `InputHintTable` + `InputHintResolver` + 可复用 `InputHintView`
  - [x] 关卡 HUD 与主菜单各自一张表 + 挂一个 `InputHintView` 实例
  - [ ] 用实际的图标代替 unit placeholder
  - [ ] 真机验收
- [ ] gamepad undo（`HUD.UndoRequested` 目前只有鼠标 / 键盘触发）
- [ ] 摇杆手感参数真机调优
- [ ] 「不改会话的 UI」打开时的手柄闸门（例如作弊码面板）

## 架构

### 三层

| 层 | 位置 | 内容 |
|---|---|---|
| 纯逻辑 | `SnekSweeperCore/GridSystem/CursorManagement/` | `CursorLocation` / `CursorPolicy` / `CursorState` / `CursorNavigator` / `CursorFeel` / `NavigationEvent` |
| Godot 适配 | `SnekSweeper/Scripts/GridSystem/GridGamepadInputListener.cs` | 读轴与面键 → 构造 `Aim` → 调 `Step` → 发事件 |
| 场景 | `HumbleGrid` / `Level1` | 合流光标位置与意图、下发策略与闸门 |

### 数据流

```
DPad / 摇杆 / 方向键 ──Input.GetVector(deadzone: 0)──> Aim(x, y, now)
                                                              │
                                        CursorNavigator.Step(event, policy, feel)
                                                              │
West / East / North ──> RevealAt / SwitchFlagAt / ChordAt      │
                                                              │
                      ┌───────────────────────────────────────┴──────────┐
                      ▼                                                  ▼
       CursorLocationChanged（换格才发）                          GridInputEmitted
                      │                                                  │
          HumbleGrid → GridCursor                       HumbleGrid 合流 → Level1
                                                                         │
                                                            GridSessionMachine.Update
```

### 光标域的四个类型

| 类型 | 角色 |
|---|---|
| `CursorLocation` | 「光标在哪」：`OnGrid(GridIndex)` / `OffGrid`。绝对定位与相对定位共用的唯一货币 |
| `CursorPolicy` | 「能不能动、被钉在哪」：`Free` / `LockedTo(index)`。与设备无关 |
| `CursorState` | 呈现态（`Free` / `Locked` / `Hidden`），**只是 `(policy, location)` 的投影**，不是独立状态 |
| `CursorNavigator` | 相对定位的状态：`(Size, Index, RepeatHold)`；`RepeatHold` 同时充当滞回记忆 |

绝对定位（鼠标）是**零状态**的纯函数：位置由指针坐标直接算出。整个光标域里只有 `CursorNavigator` 有状态。

### 菜单输入：三类输入 × 各自归属（2026-12）

| 类别 | 例子 | 形状 | 归属 |
|---|---|---|---|
| **离散信号** | 键盘键 / DPad / 面键 | 命名布尔 | `InputActions`（`menu_up` / `menu_down` / `menu_confirm`） |
| **连续值** | 左摇杆轴 | 量级 | 直连 `InputEventJoypadMotion` + `SnekGameDevKit.ScrollMenu.AxisEdge`（滞回） |
| **位置事件** | 左键点击 / 滚轮 | 坐标 + 动作 | 直连 `InputEventMouseButton`，hit test 在适配层消化成 `ClickInput(item)` |

ScrollMenu 纯逻辑在 `SnekGameDevKit.ScrollMenu`（`ScrollMenu` / `Config` / `Input` / `Effect` /
`Animator` / `IScrollMenuItem` / `AxisEdge`）；Godot 胶水在 `SnekSweeper/Scripts/UI/Common/ScrollMenu/`
（`ScrollMenuInputMapper` / `ScrollMenuViewAnimator`）—— 因为胶水要引用项目的 `InputActions`，库不能引用项目。

```
原始 InputEvent ──> ScrollMenuInputMapper ──> ScrollMenuInput(DU) ──> ScrollMenu.Handle ──> ScrollMenuEffect
                         │
                         ├─ 离散：IsActionPressed(menu_*)（先过滤 IsEcho）
                         ├─ 轴：AxisEdge.Next(v) → -1/0/+1
                         └─ 指针：hitTest(position) → ClickInput / null
```

## 决策日志

1. ✅ **光标域独立于网格域**
   「揭示 / 插旗」是网格意图（`GridInput`），「光标在哪」是导航域。两者只通过 `GridIndex` 交接，
   所以加手柄不需要动 `Grid` / `GridSessionMachine`。

2. ✅ **域模型零 nullable**
   相对定位的 `Step` 只返回新会话（光标没动 = `Index` 原样），不存在 `Outcome(Session, Intent?)`；
   面键意图按 action 分派、直接构造，"没有意图"活在控制流里而不是类型里。

3. ✅ **连续输入进域，而不是离散方向**
   事件是 `Aim(x, y, now)`；主轴选择、死区、滞回、重复节奏都在 `CursorFeel`。
   设备层 action deadzone 设 0，且 `Input.GetVector` 显式传 `deadzone: 0` —— **手感只有一个真相源**。

4. ✅ **滞回的记忆就是 `RepeatHold`**
   正按着某方向 → 用 `ExitThreshold`；否则用 `EnterThreshold`。适配层不再存"上一帧指向"，
   也就没有两份状态 desync 的可能。

5. ✅ **锁定期由域钉住 index**
   `Step` 在 `LockedTo` 时同步 index 并清按住状态，解锁后从锁定格继续（玩家决策）。

6. ✅ **开关交给引擎**
   `SetEnabled` 映射到 `SetProcess` + `SetProcessInput`（鼠标侧 `SetProcessUnhandledInput`），不另存 bool。
   停 `_Process` ⇒ 时间冻结 ⇒ 恢复时不会因 `NextFireAt` 过期而补走一步。

7. ✅ **`[ClosedEnum]` 生成器替代 `union`**
   `union` 没有 `==`（实测 CS0019），相等只能走 `Equals`（且带装箱）。生成器给出：
   单例属性 `CursorDirection.Up`、独立 case 类型供编译期穷尽 `switch`、`==` 免费。

8. ✅ **输入映射代码化**
   `InputActions`（名字清单）+ `InputMapInstaller`（事件表）+ autoload `InputMapDriver`。
   `project.godot` 的 `[input]` 段清空，`[InputMap]` 生成器弃用。
   代价：编辑器 Input Map 面板变空；收益：可 diff、可单测、remap 只是换一张事件表重建。

9. ✅ **输入闸门由会话状态推导**
   `GridSession.AcceptsInput` → `IHumbleGrid.SetInputEnabled`，不在弹窗前后做成对开关
   （成对开关迟早会在异常 / 提前 return 时漏掉）。

10. ✅ **`JoyButton` 按位置映射**
    Godot 4.7 的 C# 绑定只有 `A/B/X/Y`（没有 `West/East/North`）：`X`=西、`B`=东、`Y`=北，
    与 HUD 提示的 Reveal / Flag / Chord 位置一致。

11. ✅ **三类输入，三种归属**（2026-12-15）
    离散信号走 `InputActions`；连续值（摇杆）直连事件 + `AxisEdge` 滞回；位置事件（指针）直连事件、
    并在适配层做 hit test。action 是"命名布尔信号"，故意丢弃了值和位置——强行统一只会把差异藏起来。

12. ✅ **菜单保持事件驱动，不做每帧采样**
    `ScrollMenuInput` 的 DU 互斥性恰好对应"一个事件一个意图"。每帧采样的话，一帧里可能同时有
    "摇杆向下 + 确认按下"，单个 DU 表达不了（会退化成一批意图的列表）。

13. ✅ **`MenuInputSample` 被否决**
    把三类互斥输入塞进一个 record struct 必然出现 nullable `ClickedItem`；而 `ScrollMenuInput`
    已经是正确的 DU（`NavigateInput` / `ClickInput` / `ConfirmInput`）。域已有所需类型时不要再造平行概念。

14. ✅ **ScrollMenu 纯域 → `SnekGameDevKit`，Godot 胶水 → app**
    Layer 2 的策略（按键名）要引用项目 `InputActions`；库不能引用项目。
    所以"纯域"与"依赖项目策略的胶水"分开住——这也是 GodotGadgets / app 边界的示范。

15. ✅ **`AxisEdge` 是独立的纯类型，不属于 `ScrollMenu`**
    它只做"1D 轴值 → 方向边沿"，不关心菜单；滞回参数（0.5 / 0.35）与 `CursorFeel.Default` 同基线，
    但先各自定义，等第三个使用者出现再考虑统一。

## 手动验收清单（2026-12-05 全项通过）

- [x] 鼠标左键揭示 / 右键插旗 / 双击 chord 与改造前一致
- [x] 编辑器 Input Map 面板为空（预期，不是故障）
- [x] 手柄进关时光标出现在网格中心
- [x] DPad / 左摇杆 / 方向键都能单步移动
- [x] 长按按 0.35s + 0.09s 的节奏重复
- [x] 斜向取主轴；摇杆在阈值附近抖动不跳格
- [x] 四边钳制；回中后立刻再推只走一步
- [x] West 揭示 / East 插旗 / North chord
- [x] 首点锁定期间只能揭示记录点（插旗 / chord 无效）
- [x] 鼠标与手柄互相接管自然（谁最后动谁说了算）
- [x] 弹窗期间 dpad 不移动、面键无效；滑入 0.6s 内点按钮立刻生效
- [x] 连续 Retry 时第二次弹窗会等待输入（修复：`PopupChoiceListener` 曾复用已完成的 TCS）
- [x] 主菜单往返后光标与导航器重置到中心

## 已知约束（改代码前必看）

- **`GridGamepadInputListener.Init` 必须在节点进入场景树之后调用**：
  `_EnterTree` 里关掉处理，`Init` 才打开。
- **不要给 cursor action 设非 0 死区**，也不要给 `GetVector` 传负 deadzone（负值会取四个 action 死区的平均值）。
  阈值只归 `CursorFeel`。
- **`PopupChoiceListener.Reset()` 必须在弹窗展示之前调用**：`SlideInAsync` 第一行就 `Show()`，
  晚于那一刻重置会把 0.6s 动画期间的按键静默丢弃。
- **用 `IsActionPressed` 判定按键时必须先过滤 `IsEcho()`**：Godot 对"按住键的重复事件"同样返回 true，
  不过滤会让按住方向键连续滚动菜单。

## 输入提示组件（2026-12-17 重构）

旧的 `GamepadHintList` / `GamepadHintSegment` / `InputHintPresenter` 换成「一张表 + 一个可复用视图」，
两个场景（`HUD` / `MainMenuContainer`）只差一张表。

- **`GodotGadgets/InputProcessing/InputHint.cs` → closed DU**：
  - `Glyph(Texture2D Texture, string Label)`：手柄按键 / DPad / 鼠标等「一张贴图 + 文字」
  - `KeyCap(IReadOnlyList<string> Keys, string Label)`：键盘按键，键帽上画字符（多键帽 = keys 多条）
  - 两个形态互斥 —— 不再有「`Glyph` 为 null 只显示文字」这种空态
- **`Scripts/UI/Common/InputHintView/`**：
  - `InputHintTable`：`Gamepad(provider) / Keyboard / Mouse` 三项（空列表 = 该设备不显示提示）。
    手柄贴图随品牌变，所以存工厂；键鼠与品牌无关，直接存列表。
  - `InputHintResolver.Resolve(table, device, catalog)`：穷尽 `InputDevice`（新增形态会编译报错）。
  - `InputHintView`：`[Export] GamepadGlyphCatalog` + 订阅 `DeviceChanged` + `Init(table)`。
  - `InputHintSegment`：`InputHint` 两形态 switch 穷尽；`KeyCap`：`PanelContainer` + `StyleBoxFlat`。
- **场景侧只做两件事**：tscn 里挂一个 `InputHintView` 实例（填 `_gamepadGlyphCatalog`），
  代码里 `InputHintView.Init(HintTable)`（静态 `HintTable` 写在各场景脚本：`HUD.cs` / `MainMenuContainer.cs`）。
- 主菜单不显示设备名 label（只有提示）；`HUD.InputDeviceLabel` 保持原样。
- **占位素材**：`InputHintPlaceholder.Glyph`（`res://Art/unit.png` 最近邻放大到 16x16）。
  手柄 DPad / 摇杆、鼠标滚轮 / 左键尚无正式贴图。

## 后续

- 提示占位符换正式贴图：手柄 DPad / 摇杆、鼠标滚轮 / 左键（目前是 `InputHintPlaceholder`）
- 关卡 HUD 的 `HintTable` 只填了手柄提示（`Keyboard` / `Mouse` 是空列表，有待补）
- 手柄 Undo 映射（候选：`Back` / `左肩键`）
- `CursorFeel.Default` / `AxisEdge` 阈值真机调优（0.5 / 0.35、延迟 0.35s、间隔 0.09s 是当前基线）
- 不改会话的 UI（作弊码面板等）打开时的手柄闸门
- `IGridCursor.SetCursorPolicy` 仍可绕过 `IHumbleGrid` 直接调用，可考虑从接口摘掉
- `menu_back` action（等出现"返回上一级"的页面再加）
- "输入步进"原语统一（`CursorFeel` 与 `AxisEdge` 的差异 → 等第三个使用者出现再看）

# 手柄输入支持（Living Doc）

> 状态：**核心路径已落地**（2026-12-05 手动验收全项通过）；剩余项见「后续」一节。
> 决策日志：`✅ 已定` / `🔶 建议（待确认）` / `❓ 待定`。
> 最后更新：2026-12-05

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

## 后续

- 手柄 Undo 映射（候选：`Back` / `左肩键`）
- `CursorFeel.Default` 真机调优（阈值 0.5 / 0.35、延迟 0.35s、间隔 0.09s 是当前基线）
- 不改会话的 UI（作弊码面板等）打开时的手柄闸门
- `IGridCursor.SetCursorPolicy` 仍可绕过 `IHumbleGrid` 直接调用，可考虑从接口摘掉
- `RepeatHold.Idle` 可做成单例（锁定期每帧一次小分配）
- `PopupLayer._Ready` 里 `block input the right way` 的 todo 已部分过时（闸门已由会话接管）

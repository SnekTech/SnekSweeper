# Snek Sweeper

A minesweeper game with modern game features & nice pixel art assets.

## Todo

- [x] grid input gamepad support
- [ ] main menu input hint
  - [x] hint icon animation
  - [ ] navigation icon for gamepads
- [ ] grid undo for gamepad
- [ ] gamepad support for all GUI
  - [ ] settings
  - [ ] history
  - [ ] cheat code
  - [ ] tutorial
- [ ] refactor grid-related interfaces
- [ ] manage the *.aseprite files location from /AssetsRaw folder

## Done

- [x] accelerate cell animation, ignore player input during transition
- [x] move non-godot stuff to core project
- [x] use DTO when doing serialization
- [x] pack rust ms-toollib to a tiny library
- [x] add the GodotGadgets project to this solution, remove the dll reference
- [x] load level from game run records
  - [x] extinguish different load level sources
  - [x] lay mine use the bomb matrix from the run record
  - [x] lock input to the start index before run start
- [x] mark bomb cell when bomb revealed
  - [x] mark the revealed one red
  - [x] mark the wrong-flagged ones with cross
- [x] block player input when popup shows

## GamePlay

- [x] different difficulties
    - [x] use difficulty to init grid
    - [x] add difficulty setting UI
- [x] init grid after first click
- [x] game loop
    - [x] scene change on game win or over
- [x] cell reveal combo
    - [x] standalone combo test scene
    - [x] combo component
- [ ] charging reveal
- [x] undo ability
- [x] PRNG using PCG-random
    - [x] save random seed for each game history record
- [ ] *moving bombs every click, show the moving direction
- [x] no-guess
- [x] after win or lose, don't switch scene until player confirmed
- [ ] utilize more of ms-toollib

## User Input

- [ ] different UI for different input device
- [ ] input re-mapping
- [x] controller radial menu like Monster Hunter item selector

### controller support

- [ ] like Monster Hunter item selector
- [ ] vim-like


## Animation

- [x] cell sprite animation
    - [x] cover animation
    - [x] flag animation

## Visual Effects

- [ ] 2D lighting
- [x] balatro-like background shader
  - [x] lerp this background on scene transition
- [ ] 闪卡
- [ ] 夜光，黑暗环境下某些元素发光提示

## Save & Load

- [ ] what to save
    - [x] current difficulty
    - [x] current skin
    - [x] activated cheat code set
    - [x] game history
- [x] use JSON
- [x] save on mid-game quit
- [ ] multiple save slots
- [x] migration across different versions
- [ ] Steam cloud save

## UI

- [ ] HUD
    - [ ] half screen damage / healing effect
- [ ] circle process challenge like Apple Watch
- [x] highlight the hovering cell
    - [ ] glow effect
- [x] grid status display
    - [x] bombs remaining
- [ ] pixel art theming
    - [x] default pixel font
    - [x] button
- [x] message queue

## Skin

- [ ] skin assets
    - [x] default
    - [x] 麻将
    - [ ] poker
- [ ] UI
    - [x] change skin
- [ ] change skin on all cell components
    - [x] content
    - [ ] cover
    - [ ] flag

## Game Modes

- [x] classic
- [ ] zen mode, immersive minesweeper experience
- [ ] timing
- [ ] endless
- [x] no guess

## History Records

- [x] history screen
- [x] save/load

## Tutorial

- [ ] interactable grid & cell
- [ ] floating indicator

## Achievement

- [ ] architecture
- [ ] Steam integration

## Digital Museum

- [ ] wiki
- [ ] animation show off
- [ ] skin show off

## Cheat Code

- [x] 半透明单元格
- [ ] 15% 概率不受伤
- [x] placeholder icon

### 新游戏

- 自动售货机
- [ ] 拍卖机制
- [ ] bingo game
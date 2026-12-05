using System.Runtime.CompilerServices;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using GodotGadgets.Tasks;
using GodotTask;
using SnekSweeper.GameStateManagement;
using SnekSweeper.Widgets;
using SnekSweeperCore.AppFlow;
using SnekSweeperCore.GameHistory;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.Session;
using SnekSweeperCore.LevelManagement;
using SnekSweeperCore.SaveLoad;

namespace SnekSweeper.Levels;

[Meta(typeof(IAutoNode))]
[SceneTree]
public partial class Level1 : Node2D, ISceneScript
{
    public override void _Notification(int what) => this.Notify(what);

    [Chickensoft.AutoInject.Dependency]
    ISaveDataStore SaveData => this.DependOn<ISaveDataStore>();

    [Chickensoft.AutoInject.Dependency]
    IAppSessionHost AppSessionHost => this.DependOn<IAppSessionHost>();

    Grid _grid = null!;
    GridSession _gridSession = null!;

    GameRunRecorder _runRecorder = null!;

    public override void _EnterTree()
    {
        TheGrid.GridInputEmitted += OnGridInputEmitted;
        HUD.UndoRequested += OnUndoRequested;
    }

    public override void _ExitTree()
    {
        SaveData.NotifySaved();

        TheGrid.GridInputEmitted -= OnGridInputEmitted;
        HUD.UndoRequested -= OnUndoRequested;
    }

    public void LoadLevel(LoadLevelSource loadLevelSource)
    {
        _runRecorder = new GameRunRecorder(SaveData);
        StartGridSession();

        return;

        void StartGridSession()
        {
            var setup = loadLevelSource.ToSetup();
            var size = setup.Size;
            _grid = new Grid(size);

            TheGrid.Init(size, SaveData.CurrentSkin);
            HUD.ResetForNewRun();

            var (initialSession, effects) = GridSessionMachine.Start(_grid, setup);
            _gridSession = initialSession;
            ApplyState();
            ApplySessionEffects(effects);
        }
    }

    void SendGridEvent(GridSession.Event evt)
    {
        var (next, effects) = GridSessionMachine.Update(_gridSession, evt, TimeProvider.System);
        _gridSession = next;

        ApplyState();
        ApplySessionEffects(effects);
    }

    void ApplyState()
    {
        TheGrid.SetCursorPolicy(_gridSession.CursorPolicy);
        TheGrid.SetInputEnabled(_gridSession.AcceptsInput);
        HUD.UpdateBombCount(_grid.BombCount);
        HUD.UpdateFlagCount(_grid.FlagCount);
    }

    void ApplySessionEffects(IReadOnlyList<GridSession.Effect> effects)
    {
        foreach (var effect in effects)
        {
            ApplyGridSessionEffect(effect);
        }

        return;

        void ApplyGridSessionEffect(GridSession.Effect effect)
        {
            switch (effect)
            {
                case GridSession.Effect.PaintBoard:
                    TheGrid.Paint(_grid);
                    break;

                case GridSession.Effect.Render render:
                    TheGrid.ApplyGridOutcome(render.Outcome);
                    break;

                case GridSession.Effect.TriggerInitEffects:
                    TheGrid.TriggerInitEffects();
                    break;

                case GridSession.Effect.OngoingRunChanged ongoingRunChanged:
                    _runRecorder.SaveOngoingRun(ongoingRunChanged.OngoingGame);
                    break;

                case GridSession.Effect.IncreaseCombo:
                    HUD.IncreaseCombo();
                    break;

                case GridSession.Effect.FinishRun finishRun:
                    _runRecorder.FinishRun(finishRun.LatestRun);
                    break;

                case GridSession.Effect.AskForWinChoice:
                    HandleAskForWinChoice().Forget();
                    break;

                case GridSession.Effect.AskForLoseChoice { LatestRun: var latestRun }:
                    HandleAskForLoseChoice(latestRun).Forget();
                    break;

                case GridSession.Effect.PlayCongratulationEffects:
                    TheGrid.PlayCongratulationEffects();
                    break;

                default:
                    throw new SwitchExpressionException();
            }
        }
    }

    async GDTaskVoid HandleAskForWinChoice()
    {
        var choice = await HUD.ShowAndGetChoiceOnWinAsync(this.GetCancellationTokenOnTreeExit());

        Action handleChoiceAction = choice switch
        {
            PopupChoiceOnWin.NewGame => NewGame,
            PopupChoiceOnWin.Leave => BackToMainMenu,
            _ => delegate { },
        };
        handleChoiceAction();
    }

    async GDTaskVoid HandleAskForLoseChoice(GameRunRecord latestRun)
    {
        var choice = await HUD.ShowAndGetChoiceOnLoseAsync(this.GetCancellationTokenOnTreeExit());
        Action handleChoiceAction = choice switch
        {
            PopupChoiceOnLose.Retry => () => Retry(latestRun),
            PopupChoiceOnLose.NewGame => NewGame,
            PopupChoiceOnLose.Leave => BackToMainMenu,
            _ => delegate { },
        };
        handleChoiceAction();
    }

    void OnGridInputEmitted(GridInput input) => SendGridEvent(new GridSession.Event.PlayerInput(input));

    void OnUndoRequested() => SendGridEvent(new GridSession.Event.UndoRequested());

    void NewGame()
    {
        var newGameSource = LoadLevelSource.CreateRegularStart(SaveData.State.MainSetting);
        AppSessionHost.Send(new AppSession.Event.NewGame(newGameSource));
    }

    void BackToMainMenu()
    {
        AppSessionHost.Send(new AppSession.Event.BackToMainMenu());
    }

    void Retry(GameRunRecord runRecord)
    {
        var newGameSource = new FromRunRecord(runRecord);
        AppSessionHost.Send(new AppSession.Event.NewGame(newGameSource));
    }
}

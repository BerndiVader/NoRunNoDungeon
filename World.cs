using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class World : Node
{

	private const int MAP_VIEWPORT_X=33;
	private const int MAP_VIEWPORT_Y=18;
	private const float TILE_SIZE=16f;
	private const int LEVEL_ADD_TIMEOUT=40;

	public static World instance;
	public static Viewport root;
	public static Vector2 RESOLUTION=new Vector2(512f,288f);

	public static void Init(Viewport viewPort)
	{
		root=viewPort;
	}	

	public static void MergeMaps(Level newLevel, Level nextLevel) 
	{
		int lx=(int)newLevel.GetUsedRect().End.x;

		for(int x=0;x<MAP_VIEWPORT_X;x++) 
		{
			for(int y=0;y<MAP_VIEWPORT_Y;y++)
			{
				int cellValue=nextLevel.GetCell(x,y);
				Vector2 tileCoord=nextLevel.GetCellAutotileCoord(x,y);
				newLevel.SetCell(lx+x,y,cellValue,false,false,false,tileCoord);
			}
		}
	}

	public static void ChangeScene(PackedScene newScene)
	{
		Worker.Gc();
		Node currentScene=root.GetTree().CurrentScene;
		root.AddChild(newScene.Instance());
		root.RemoveChild(currentScene);

		switch(currentScene.GetType().Name)
		{
			case "World":
				((World)currentScene).FreeWorld();
				break;
			default:
				if(!currentScene.IsQueuedForDeletion())
				{
					currentScene.QueueFree();
				}
				break;
		}

	}

	public static void OnObjectExitedScreen(Node node)
	{
		if(!node.IsQueuedForDeletion())
		{
			if(state==Gamestate.RUNNING&&PlayerCamera.instance.Zoom.x==1f)
			{
				node.CallDeferred("queue_free");
			}
			else if(node is Node2D node2d)
			{
				Worker.CleanupCandit(node2d);
			}
		}
	}

	public static void Quit() 
	{
		Worker.Stop();
		instance?.FreeWorld();
		root.GetTree().Quit();
	}
	 
	public static Level level;
	private static Level cachedLevel;
	public TileSet tileSet;
	private Background background;
	public Renderer renderer;
	public CanvasLayer uiLayer;
	public InputController input;
	public List<int>levels;
	private int currentLevel,nextLevel;
	private static Gamestate lastState;
	public static Gamestate state;

	private delegate void Goal(float delta);
	private Goal goal;

	public string currentLevelName=string.Empty;

	private Vector2 levelLastPosition;
	private float overall_distance;
	private float current_distance;
	public int overall_coins;
	public int overall_prisoners;

	public readonly AudioStreamPlayer musicPlayer=new AudioStreamPlayer();

	public override void _Ready()
	{
		musicPlayer.Bus="Background";
		OnMusicFinishedPlaying();
		musicPlayer.Connect("finished",this,nameof(OnMusicFinishedPlaying));
		AddChild(musicPlayer);
		musicPlayer.Play();

		uiLayer=GetNode<CanvasLayer>(nameof(CanvasLayer));

		ResourceUtils.camera.Instance<PlayerCamera>();
		if(GameSettings.current.Usage==Viewport.UsageEnum.Usage2d)
		{
			GetNode("WorldEnvironment").QueueFree();
		}
		else if(GetNodeOrNull("WorldEnvironment") is WorldEnvironment env)
		{
			env.Environment.GlowEnabled=GameSettings.current.Glow;
        }
		input=ResourceUtils.GetInputController(uiLayer);
		renderer=GetNode<Renderer>("Renderer");

		levels=Enumerable.Range(0,ResourceUtils.levels.Count).ToList();
		tileSet=ResourceUtils.tilesets[MathUtils.RandomRange(0,ResourceUtils.tilesets.Count)];
		currentLevel=GetALevel();
		level=(Level)ResourceUtils.levels[currentLevel].Instance();
		currentLevelName=ResourceUtils.levels[currentLevel].ResourcePath.GetFile().BaseName();		
		nextLevel=GetALevel(currentLevel);
		cachedLevel=(Level)ResourceUtils.levels[nextLevel].Instance();
		MergeMaps(level,cachedLevel);

		ResourceUtils.player.Instance();
		Player.Lives(ResourceUtils.PLAYER_LIVES_DEFAULT,true);
		Player.instance.AddChild(PlayerCamera.instance);

		background=(Background)ResourceUtils.background.Instance();

		renderer.AddChild(level);
		renderer.AddChild(Player.instance);
		renderer.AddChild(background);

		overall_distance=current_distance=0f;
		overall_coins=0;
		overall_prisoners=0;

		ResourceUtils.hud.Instance();
		uiLayer.AddChild(HUD.instance);
		HUD.instance.UpdateLives();
		HUD.instance.UpdateCurrentLevel(currentLevelName);
		HUD.instance.UpdatePrisoners(0);
		
		SetGamestate(Gamestate.RUNNING);
	}

    public override void _PhysicsProcess(float delta)
    {
		input.Poll();
		goal(delta);
    }

	private void Tick(float delta) 
	{
		levelLastPosition=level.Position;
		Vector2 movement=level.direction*level.speed*delta;
		level.MoveLocalX(movement.x);
		level.MoveLocalY(movement.y);

		if(state!=Gamestate.RUNNING)
		{
			return;
		}

		if(-level.Position.x>=level.pixelLength-RESOLUTION.x)
		{
			SetGamestate(Gamestate.SCENE_CHANGE);
			return;
		}

		current_distance+=Mathf.Abs(level.Position.x-levelLastPosition.x);
		current_distance+=Mathf.Abs(level.Position.y-levelLastPosition.y);
		HUD.instance.UpdateDistance(overall_distance+current_distance);

		if(!level.settings.noStop&&level.direction.y!=0f)
		{
			float maxY=level.pixelHeight.y-RESOLUTION.y;
			float clamp=Mathf.Clamp(level.Position.y,0f,maxY);

			if(clamp!=level.Position.y)
			{
				level.Position=new Vector2(level.Position.x,clamp);
				if(level.settings.autoRestore)
				{
					if(level.settings.restoreToDefault)
					{
						level.DEFAULT_SETTING.Restore();
					}
					else
					{
						level.settings.Restore();
					}
				}
				else
				{
					level.direction=Vector2.Zero;
				}
			}
			
		}
	}

	private void SceneRunning(float delta)
	{
		if(input.Pause())
		{
			GetTree().Paused^=true;
			if(GetTree().Paused)
			{
				lastState=state;
				SetGamestate(Gamestate.PAUSED);
				PauseUI pause=(PauseUI)ResourceUtils.pause.Instance();
				pause.PauseMode=PauseModeEnum.Process;
				instance.uiLayer.AddChild(pause);
				Renderer.instance.trailbottom.Visible=Renderer.instance.trailtop.Visible=false;
			}
		}
		else if(input.Quit())
		{
			CallDeferred(nameof(RestartLevel),false);
			return;
		}

		Tick(delta);
	}

	private void SceneChanged(float delta)
	{
		if(level.IsInsideTree())
		{
			Player.instance.inventory.ResetCoins();
			Player.instance.inventory.ResetPrisoners();
			Player.instance.inventory.ApplyCoins(0);
			Player.instance.inventory.ApplyPrisoners(0);
			HUD.instance.UpdateCurrentLevel(currentLevelName);
			SetGamestate(Gamestate.RUNNING);
			Tick(delta);
		}
	}

	public void ResetGamestate()
	{
		SetGamestate(lastState);
	}

	private void SceneChange(float delta)
	{
		if(level!=null&&IsInstanceValid(level)&&level.IsInsideTree())
		{
			Tick(delta);
		}
	}

	private void SceneIdle(float delta) {}

	public void SetGamestate(Gamestate s)
	{
		lastState=state;
		state=s;
		switch(state)
		{
			case Gamestate.RESTART:
				goal=SceneIdle;
				break;
			case Gamestate.SCENE_CHANGED:

				goal=SceneChanged;
				break;
			case Gamestate.SCENE_CHANGE:
				Worker.SetStatus(Worker.State.PREPARELEVEL);
				goal=SceneChange;
				break;
			case Gamestate.DIEING:
			case Gamestate.RUNNING:
			case Gamestate.BONUS:
			case Gamestate.BOSS:
				PlayerCamera.instance.FixedCamMode();
				musicPlayer.StreamPaused=false;
				goal=SceneRunning;
				break;
			case Gamestate.KEEP:
				musicPlayer.StreamPaused=false;
				break;
			case Gamestate.RUNNING_FREECAM:
				musicPlayer.StreamPaused=false;
				PlayerCamera.instance.FreeCamMode(level.usedRect2);
				goal=SceneRunning;
				break;
			case Gamestate.SHOP:
				PlayerCamera.instance.FixedCamMode();
				musicPlayer.StreamPaused=true;
				goal=SceneRunning;
				break;
		}
	}

	public void RestoreGamestate()
	{
		state=lastState;
		switch(state)
		{
			case Gamestate.SCENE_CHANGED:
				goal=SceneChanged;
				break;
			case Gamestate.SCENE_CHANGE:
				goal=SceneChange;
				break;
			case Gamestate.RUNNING:
			case Gamestate.DIEING:
			case Gamestate.BONUS:
				goal=SceneRunning;
				break;
			default:
				goal=SceneIdle;
				break;
		}
	}

	public void RestartLevel(bool keepLevel=false)
	{
		Player.instance.inventory.ResetCoins();
		Player.instance.inventory.ApplyCoins(0);
		Player.instance.ClearBuffs();

		Player.instance.inventory.ResetPrisoners();
		HUD.instance.UpdatePrisoners(0);
		
		current_distance=0f;
		
		SetGamestate(Gamestate.RESTART);
		renderer.RemoveChild(level);
		if(!keepLevel)
		{
			Worker.Gc();
			currentLevel=GetALevel(nextLevel);
		}
		level=(Level)ResourceUtils.levels[currentLevel].Instance();
		currentLevelName=ResourceUtils.levels[currentLevel].ResourcePath.GetFile().BaseName();

		MergeMaps(level,cachedLevel);
		renderer.AddChild(level);

		Player.instance.RemoveChild(PlayerCamera.instance);
		Player.instance.QueueFree();
		ResourceUtils.player.Instance();
		Player.instance.AddChild(PlayerCamera.instance);
		renderer.AddChild(Player.instance);
		
		HUD.instance.UpdateLives();
		HUD.instance.UpdateCurrentLevel(currentLevelName);
		SetGamestate(Gamestate.RUNNING);
	}

	public void PrepareAndChangeLevel()
	{
		overall_distance+=current_distance;
		current_distance=0f;

		overall_prisoners+=Player.instance.inventory.ResetPrisoners();
		overall_coins+=Player.instance.inventory.ResetCoins();

		RemoveALevel(currentLevel);
		currentLevel=nextLevel;
		currentLevelName=ResourceUtils.levels[currentLevel].ResourcePath.GetFile().BaseName();
		nextLevel=GetALevel(currentLevel);

		Level newLevel=cachedLevel!=null?cachedLevel:(Level)ResourceUtils.levels[currentLevel].Instance();
		cachedLevel=(Level)ResourceUtils.levels[nextLevel].Instance();
		MergeMaps(newLevel,cachedLevel);
		renderer.CallDeferred("add_child",newLevel);

		int timeout=0;
		while(!newLevel.IsInsideTree()&&timeout<LEVEL_ADD_TIMEOUT)
		{
			timeout++;
			OS.DelayMsec(1);
		}
		if(timeout>=LEVEL_ADD_TIMEOUT)
		{
			GD.Print("Add new level to tree timeout.");
		}
		Vector2 position=level.Position;
		newLevel.SetDeferred("position",new Vector2(-(Mathf.Abs(position.x)-(level.pixelLength-RESOLUTION.x))-TILE_SIZE,position.y));
		renderer.CallDeferred("remove_child",level);

		long stamp=0L;
		while(IsInstanceValid(level)&&level.IsInsideTree())
		{
			OS.DelayMsec(1);
			stamp++;
		}

		level=newLevel;
		SetGamestate(Gamestate.SCENE_CHANGED);
	}

	private int GetALevel()
	{
		return levels[MathUtils.RandomRange(0,levels.Count)];
	}
	private int GetALevel(int nodub)
	{
		int next;
		do
		{
			next=MathUtils.RandomRange(0,levels.Count);
		}
		while(levels[next]==nodub&&levels.Count>1);
		return levels[next];
	}
	private void RemoveALevel(int index)
	{
		if(!ResourceUtils.DEBUG&&levels.Contains(index))
		{
			levels.Remove(index);
		}
	}

	public void FreeWorld()
	{
		SetGamestate(Gamestate.RESTART);
		if(cachedLevel!=null)
		{
			cachedLevel.FreeLevel();
		}
		HUD.instance?.QueueFree();
		input.Free();
		instance=null;
		QueueFree();
	}

	public override void _Notification(int what)
	{
		if(what==MainLoop.NotificationWmQuitRequest)
		{
			Quit();
		}
		base._Notification(what);
	}
	public override void _EnterTree()
	{
		instance=this;
		GetTree().CurrentScene=this;
	}

	private void OnMusicFinishedPlaying()
	{
		musicPlayer.Stream=ResourceLoader.Load<AudioStreamMP3>(ResourceUtils.ingameMusic[MathUtils.RandomRange(0,ResourceUtils.ingameMusic.Count)]);
	}
}

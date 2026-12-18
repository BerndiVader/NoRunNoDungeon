using Godot;

public class Gate : KinematicBody2D,ISwitchable
{
    private static readonly AudioStream TELEPORT_FX=ResourceLoader.Load<AudioStream>("res://sounds/ingame/12_Player_Movement_SFX/88_Teleport_02.wav");
    private static readonly AudioStreamMP3 CLOSE_FX=ResourceLoader.Load<AudioStreamMP3>("res://sounds/ingame/06_door_close_1.mp3");
    private static readonly AudioStream LOCKED_FX=ResourceLoader.Load<AudioStream>("res://sounds/ingame/02_chest_close_2.wav");
    private static readonly AudioStream UNLOCK_FX=ResourceLoader.Load<AudioStream>("res://sounds/ingame/01_chest_open_4.wav");

    private const string ID="companion";

    private enum STYLE
    {
        STEEL,
        WOOD,
    }
    private enum TYPE
    {
        ENTRY,
        EXIT,
        EXIT_WITH_0Y,
        EXIT_WITH_DY
    }

    [Export] private bool PHYSICAL=false;
    [Export] private float FRICTION=1f;
    [Export] private Vector2 GRAVITY=new Vector2(0f,900f);

    [Export] private bool USE_KEY=false;
    [Export] private long KEY_ID=0L;

    [Export] private string companionID="";
    [Export] private TYPE type=TYPE.ENTRY;
    [Export] private STYLE style=STYLE.WOOD;
    [Export] private bool closed=false;
    [Export] private bool visible=true;
    [Export] private bool auto_gate=false;
    [Export] private Gamestate changeStateTo=Gamestate.BOSS;
    [Export] private bool oneTime=true;
    [Export] private bool oneWay=false;
    [Export] private string switchID="";
    [Export] private Vector2 CUSTOM_LEVEL_POSITION=Vector2.Zero;
    [Export] private Godot.Collections.Dictionary<string,object> LEVEL_SETTINGS=Settings.DEFAULT_LEVEL_SETTINGS.Duplicate();

    private bool active=false;
    private bool used=false;
    private Vector2 restorePosition=Vector2.Zero;
    private Vector2 velocity=Vector2.Zero;

    private Settings settings,restoreSettings;
    private Gamestate gamestate;
    private AnimatedSprite sprite;
    private Position2D position2D;

    private Lock _lock;

    public override void _Ready()
    {
        VisibilityNotifier2D notifier=GetNode<VisibilityNotifier2D>(nameof(VisibilityNotifier2D));
        notifier.Connect("screen_exited",World.instance,nameof(World.OnObjectExitedScreen),new Godot.Collections.Array(this));

        Area2D area=GetNode<Area2D>(nameof(Area2D));
        area.Connect("body_entered",this,nameof(OnBodyEntered));
        area.Connect("body_exited",this,nameof(OnBodyExited));        

        SetProcess(false);
        SetPhysicsProcess(PHYSICAL||active);
        SetProcessInput(false);

        AddToGroup(GROUPS.SWITCHABLES.ToString());

        Visible=visible;

        if(changeStateTo!=Gamestate.KEEP)
        {
            oneTime=true;
        }

        sprite=GetNode<AnimatedSprite>(nameof(AnimatedSprite));
        sprite.Animation=style.ToString();
        sprite.Frame=closed?4:0;

        if(CUSTOM_LEVEL_POSITION!=Vector2.Zero)
        {
            position2D=GetNode<Position2D>(nameof(Position2D));
            position2D.Position=CUSTOM_LEVEL_POSITION;
        }

        if(Settings.Usable(LEVEL_SETTINGS))
        {
            Settings.Populate(LEVEL_SETTINGS);
            settings=new Settings(World.level,LEVEL_SETTINGS);
        }

        if(USE_KEY&&KEY_ID!=0L)
        {
            AddUserSignal("unlock");
            Connect("unlock",this,nameof(OnUnlock));
            _lock=Lock.Create(sprite,KEY_ID);
            AddChild(_lock);
            sprite.Frame=4;
        }
        else
        {
            _lock=null;
        }
    }

    public override void _PhysicsProcess(float delta)
    {
        if(PHYSICAL)
        {
            MovePhysical(delta);
        }
        if(!active)
        {
            return;
        }

        if(Player.instance.input.JustInteract||auto_gate)
        {
            if(USE_KEY)
            {
                Renderer.instance.PlaySfx(LOCKED_FX,GlobalPosition);
                return;
            }

            active=false;
            SetPhysicsProcess(PHYSICAL||active);
            if(oneTime&&used)
            {
                closed=true;
                sprite.Play();
                return;
            }
            used=true;

            if(type==TYPE.ENTRY)
            {
                if(changeStateTo!=Gamestate.KEEP)
                {
                    gamestate=World.state;
                    World.instance.SetGamestate(changeStateTo);
                    restorePosition=World.level.Position;
                }
            }
            else if(oneTime)
            {
                closed=true;
                sprite.Play();
            }

            if(settings!=null)
            {
                restoreSettings=World.level.settings;
                settings.Set();
            }

            Dust dust=ResourceUtils.dust.Instance<Dust>();
            dust.type=Dust.TYPE.DISAPPEAR;
            dust.Position=World.level.ToLocal(Player.instance.GlobalPosition);
            World.level.AddChild(dust);

            GetTree().CallGroup(GROUPS.SWITCHABLES.ToString(),nameof(TeleportCall),ID+companionID,GetInstanceId());
        }
    }

    private void MovePhysical(float delta)
    {
        velocity+=GRAVITY*delta;
        KinematicCollision2D collision=MoveAndCollide(velocity*delta);

        if(collision!=null) 
        {
            velocity=velocity.Slide(collision.Normal)*FRICTION;

            if(collision.Collider is Platform platform)
            {
                Vector2 rest=collision.Remainder.Slide(collision.Normal);
                MoveAndCollide(rest);
                velocity.x=platform.Velocity.x;
            }

        }        
    }


    private void OnBodyEntered(Node node)
    {
        if(!closed&&!active)
        {
            active=true;
            SetPhysicsProcess(PHYSICAL||active);
        }
    }

    private void OnBodyExited(Node node)
    {
        if(active)
        {
            active=false;
            SetPhysicsProcess(PHYSICAL||active);
        }
    }

    public void TeleportCall(string id,ulong instance)
    {
        if(instance!=GetInstanceId()&&id==ID+companionID)
        {
            Renderer.instance.PlaySfx(TELEPORT_FX,GlobalPosition);

            if(changeStateTo!=Gamestate.KEEP)
            {
                if(oneTime&&used)
                {
                    closed=true;
                    sprite.Frame=0;
                    sprite.Play();
                    Renderer.instance.PlaySfx(CLOSE_FX,GlobalPosition);
                }
                TeleportLevel();
            }
            else
            {
                if(oneTime)
                {
                    closed=true;
                    sprite.Frame=0;
                    sprite.Play();
                    Renderer.instance.PlaySfx(CLOSE_FX,GlobalPosition);
                }
                TeleportPlayer();
            }
        }
    }

    private void TeleportLevel()
    {
        Player.instance.Teleport(true);
        Vector2 offset=World.RESOLUTION/2-Renderer.instance.ToLocal(position2D!=null?position2D.GlobalPosition:GlobalPosition);
        Vector2 targetPosition=restorePosition!=Vector2.Zero?restorePosition:World.level.Position+offset;

        if(type==TYPE.EXIT_WITH_0Y)
        {
            targetPosition.y=0f;
        }

        SceneTreeTween tween=GetTree().CreateTween();
        tween.TweenProperty(World.level,"position",targetPosition,0.1f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(this,nameof(TeleportPlayer));

    }

    private void TeleportPlayer()
    {
        Player.instance.GlobalPosition=GlobalPosition;

        Dust dust=ResourceUtils.dust.Instance<Dust>();
        dust.type=Dust.TYPE.APPEAR;
        dust.Position=World.level.ToLocal(Player.instance.GlobalPosition);
        World.level.AddChild(dust);        

        Player.instance.Teleport(false);

        if(oneWay)
        {
            sprite.Frame=0;
            sprite.Play();
            Renderer.instance.PlaySfx(CLOSE_FX,GlobalPosition);
        }

        if(type==TYPE.ENTRY&&changeStateTo!=Gamestate.KEEP)
        {
            World.instance.SetGamestate(gamestate);
        }

        if(Settings.Usable(LEVEL_SETTINGS))
        {
            if(restoreSettings!=null&&!settings.restoreToDefault)
            {
                restoreSettings.Set();
            }
            else
            {
                World.level.DEFAULT_SETTING.Restore();
            }
        }
    }

    public void SwitchCall(string id)
    {
        if(id==switchID)
        {
            switch(closed)
            {
                case true:
                    sprite.Frame=sprite.Frames.GetFrameCount(style.ToString());
                    sprite.Play(null,true);
                    closed=false;
                    break;
                case false:
                    sprite.Frame=0;
                    sprite.Play();
                    closed=true;
                    break;
            }
            Renderer.instance.PlaySfx(CLOSE_FX,GlobalPosition);
        }
    }

    private void OnUnlock()
    {
        _lock=null;
        USE_KEY=false;

        Renderer.instance.PlaySfx(UNLOCK_FX,GlobalPosition);

        sprite.Frame=sprite.Frames.GetFrameCount(style.ToString());
        sprite.Play(null,true);
    }
}

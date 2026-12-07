using Godot;

public class PrisonerExit : KinematicBody2D,ISwitchable
{

    [Export] private bool PHYSICAL=true;
    [Export] private float FRICTION=1f;
    [Export] private Vector2 GRAVITY=new Vector2(0f,900f);
    [Export] private string SWITCH_ID=string.Empty;
    [Export] private string CALL_ID=string.Empty;

    private bool used=false;
    private Vector2 velocity=Vector2.Zero;

    public override void _Ready()
    {
        VisibilityNotifier2D notifier=GetNode<VisibilityNotifier2D>(nameof(VisibilityNotifier2D));
        notifier.Connect("screen_exited",World.instance,nameof(World.OnObjectExitedScreen),new Godot.Collections.Array(this));

        Area2D area=GetNode<Area2D>(nameof(Area2D));
        area.Connect("body_entered",this,nameof(OnBodyEntered));

        SetProcess(false);
        SetPhysicsProcess(PHYSICAL);
        SetProcessInput(false);

        if(SWITCH_ID!=string.Empty)
        {
            AddToGroup(GROUPS.SWITCHABLES.ToString());
        }
    }

    public override void _PhysicsProcess(float delta)
    {
        if(PHYSICAL)
        {
            MovePhysical(delta);
        }
    }


    private void OnBodyEntered(Node node)
    {
        if(!used&&node is Prisoner prisoner)
        {
            used=true;

            Dust dust=ResourceUtils.dust.Instance<Dust>();
            dust.Scale=new Vector2(0.75f,0.75f);
            dust.type=Dust.TYPE.DISAPPEAR;
            dust.Position=prisoner.Position;
            World.level.AddChild(dust);

            prisoner.CallDeferred("OnScreenExited");

            if(CALL_ID!=string.Empty)
            {
                GetTree().CallGroup(GROUPS.SWITCHABLES.ToString(),"SwitchCall",CALL_ID);
            }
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

    public void SwitchCall(string id)
    {
        if(SWITCH_ID!=string.Empty&&SWITCH_ID==id)
        {
            
        }
        
    }

}

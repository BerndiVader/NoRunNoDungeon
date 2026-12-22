using Godot;
using System;

public class PhysicsBlockExt : PhysicsObject,IRideable
{
    private static readonly PackedScene block=ResourceLoader.Load<PackedScene>("res://obstacles/PhysicsBlock.tscn");

    [Export] protected float BOUNCE_SPEED=20f;
    [Export] protected float STOP_FORCE=1300f;
    [Export] protected bool CARRIEABLE=true;

    protected readonly Vector2 UP_DIRECTION=new Vector2(8f,8f);
    protected readonly Vector2 SNAP=new Vector2(0f,16f);

    protected Platform riding;
    protected int ridingFrames;    

    private CollisionShape2D collision;
    public StaticBody2D staticBody;
    private bool carried=false;
    private uint mask,layer,maskStatic;

    private float push=0f;

    public bool Carrieable=>CARRIEABLE;
    public Vector2 Size=>((RectangleShape2D)collision.Shape).Extents*2f;
    public Platform RidingPlatform=>riding;

    public override void _Ready()
    {
        base._Ready();
        
        collision=GetNode<CollisionShape2D>(nameof(CollisionShape2D));
        staticBody=GetNode<StaticBody2D>(nameof(StaticBody2D));

        staticBody.AddUserSignal("push");
        staticBody.Connect("push",this,nameof(Push));
        AddUserSignal("push");
        Connect("push",this,nameof(Push));

        mask=CollisionMask;
        layer=CollisionLayer;
        maskStatic=staticBody.CollisionMask;

        if(carried)
        {
            CollisionLayer=CollisionMask=staticBody.CollisionMask=0u;
            SetPhysicsProcess(false);
        }

        Vector2 size=((RectangleShape2D)collision.Shape).Extents*2f;
        Vector2 start=collision.Position-(size*0.5f);

        notifier2D.Rect=new Rect2(start,size);
        notifier2D.Scale=Scale;
        notifier2D.Rotation=Rotation;
    }

    public override void _Draw()
    {
        if(ResourceUtils.DEBUG_EXT)
        {
            DrawSetTransform(Vector2.Zero,0,new Vector2(0.25f,0.25f));

            DrawString(
                HUD.instance.GetFont("font"),
                new Vector2(-10f,-40f),
                $"{push}"
            );
        }
    }

    public override void _PhysicsProcess(float delta)
    {
        Navigation(delta);

        if(ResourceUtils.DEBUG_EXT)
        {
            Update();
        }        
    }

    protected virtual void Navigation(float delta)
    {
        velocity+=GRAVITY*delta;
        if(push!=0f)
        {
            velocity.x=push;
            push=Mathf.MoveToward(push,0f,STOP_FORCE*delta);
        }
        velocity=MoveAndSlideWithSnap(velocity,SNAP,UP_DIRECTION,true,4,0f,true);

        int slides=GetSlideCount();
        bool contact=false;
        
        for(int i=0;i<slides;i++)
        {
            var collision=GetSlideCollision(i);

            if(collision.Collider.HasUserSignal(STATE.damage.ToString()))
            {
                if(collision.Normal.y<-0.5f)
                {
                    velocity.y=-BOUNCE_SPEED;
                }
                else if(Mathf.Abs(collision.Normal.x)>0.5f&&Mathf.Sign(collision.Normal.x)!=Mathf.Sign(velocity.x))
                {
                    velocity.x=collision.Normal.x*Mathf.Max(Mathf.Abs(velocity.x),BOUNCE_SPEED);
                }
                continue;
            }

            if(collision.Normal.y>=-0.9f) continue;

            if(collision.Collider is IRideable rideable&&rideable.RidingPlatform!=null)
            {
                riding=rideable.RidingPlatform;
                ridingFrames=0;
                contact=true;
            }

        }

        if(!contact&&riding!=null&&++ridingFrames>3)
        {
            riding=null;
        }

        if(push==0f)
        {
            if(riding!=null)
            {
                velocity.x=riding.Velocity.x;
            }
            else
            {
                StopX(delta);
            }
        }

    }

    protected virtual void StopX(float delta)
    {
        velocity.x=Mathf.Max(Mathf.Abs(velocity.x)-STOP_FORCE*delta,0f)*Mathf.Sign(velocity.x);
    }

    public void Place(Vector2 position)
    {
        if(carried)
        {
            Position=position;
            carried=false;
            CollisionLayer=layer;
            CollisionMask=mask;
            staticBody.CollisionMask=maskStatic;
            Scale=Vector2.One;
            SetPhysicsProcess(true);
            World.level.CallDeferred("add_child",this);
        }
    }

    public PhysicsBlockExt Carry()
    {
        if(CARRIEABLE&&!carried)
        {
            SetPhysicsProcess(false);
            carried=true;
            CollisionLayer=CollisionMask=staticBody.CollisionMask=0u;
            PhysicsBlockExt load=block.Instance<PhysicsBlockExt>();
            load.carried=true;
            CallDeferred("queue_free");
            return load;
        }
        else
        {
            return null;
        }
    }

    protected void Push(float speed)
    {
        push+=speed;
    }

    public override void OnScreenExited()
    {
        if(!carried)
        {
            base.OnScreenExited();
        }
    }

}

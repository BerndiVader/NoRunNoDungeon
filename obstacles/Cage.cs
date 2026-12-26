using Godot;
using System;

public class Cage : KinematicMonster
{
    private static readonly PackedScene PRISONER_PACK=ResourceLoader.Load<PackedScene>("res://enemies/Prisoner.tscn");

    private const float SHAKE_MIN=0.2f;
    private const float SHAKE_MAX=5f;
    private const float SHAKE_DECAY=0.8f;

    [Export]private bool USE_PHYSICS=true;
    [Export]private bool ONE_WAY_COLL=false;
    [Export]private bool USE_KEY=false;
    [Export]private long KEY_ID=0L;

    private AnimatedSprite princess;
    private Sprite help;
    private Lock _lock;

    private float princessTimer=0f;
    private uint COLLISION_MASK;
    private uint COLLISION_MASK_DAMAGE=(uint)(PHYSICS_LAYER.BULLET|PHYSICS_LAYER.WEAPON);
    
    private float shake=0f;

    public override void _Ready()
    {
        base._Ready();

        animationPlayer=GetNode<AnimationPlayer>(nameof(AnimationPlayer));
        princess=GetNode<AnimatedSprite>(nameof(princess));
        princess.Playing=true;

        help=GetNode<Sprite>(nameof(help));
        help.Visible=false;

        CollisionMask=(uint)
        (
            PHYSICS_LAYER.COLLIDEABLE|
            PHYSICS_LAYER.WEAPON|
            PHYSICS_LAYER.BULLET|
            PHYSICS_LAYER.ENEMIE|
            PHYSICS_LAYER.OBSTACLE|
            PHYSICS_LAYER.BONUS|
            PHYSICS_LAYER.PLATFORM|
            PHYSICS_LAYER.LEVEL
        );
        
        COLLISION_MASK=CollisionMask;
        COLLISION_MASK_DAMAGE=COLLISION_MASK&~COLLISION_MASK_DAMAGE;

        if(ONE_WAY_COLL)
        {
            CollisionShape2D collision=staticBody.GetNode<CollisionShape2D>(nameof(CollisionShape2D));
            collision.OneWayCollision=true;
            collision.OneWayCollisionMargin=5f;
        }

        if(USE_KEY)
        {
            AddUserSignal("unlock");
            Connect("unlock",this,nameof(OnUnlock));

            staticBody.Disconnect(STATE.damage.ToString(),this,nameof(OnDamage));
            Disconnect(STATE.damage.ToString(),this,nameof(OnDamage));

            COLLISION_MASK=COLLISION_MASK_DAMAGE;
            CollisionMask=COLLISION_MASK_DAMAGE;
            _lock=Lock.Create(animationController,KEY_ID);
            AddChild(_lock);
        }
        else
        {
            _lock=null;
        }

        OnIdle();
    }

    public override void _PhysicsProcess(float delta)
    {
        base._PhysicsProcess(delta);
        UpdateShake();
        goal(delta);
    }

    protected override void Idle(float delta)
    {
        princessTimer+=delta;
        if(princessTimer>3f)
        {
            help.Visible^=true;
            princessTimer=0f;
            if(MathUtils.RandBool())
            {
                princess.FlipH^=true;
            }
        }

        Navigation(delta);
    }

    protected override void Damage(float delta)
    {
        if(!animationPlayer.IsPlaying())
        {
            SetDeferred("collision_mask",COLLISION_MASK);

            if(health<=0f)
            {
                OnDie();
            }
            else
            {
                OnIdle();
            }            
        }
        Navigation(delta);
    }

    protected override void Navigation(float delta)
    {
        if(USE_PHYSICS)
        {
            base.Navigation(delta);
        }
    }

    protected override void OnIdle()
    {
        if(state!=STATE.idle)
        {
            animationPlayer.Play("SETUP");
            base.OnIdle();
        }
    }

    protected override void OnDamage(Node2D node=null,float amount=0f,bool overrideDestroyable=false)
    {
        if(state!=STATE.damage&&state!=STATE.die)
        {
            if(node==null)
            {
                node=this;
            }
            else if(node is Player)
            {
                attacker=Player.instance;
            }

            Renderer.instance.Shake(1f);
            shake=SHAKE_MAX;

            lastState=state;
            state=STATE.damage;

            if(DESTORYABLE||overrideDestroyable)
            {
                if(USE_KEY)
                {
                    health=0f;
                }
                health-=amount;
                if(amount!=0f&&health>0f)
                {
                    HealthNotifier(health);
                }
            }

            SetDeferred("collision_mask",COLLISION_MASK_DAMAGE);

            animationPlayer.Play("HIT");
            goal=Damage;
        }
        
    }

    protected override void OnDie()
    {
        if(state!=STATE.die)
        {
            lastState=state;
            state=STATE.die;

            Prisoner prisoner=PRISONER_PACK.Instance<Prisoner>();
            prisoner.Position=World.level.ToLocal(princess.GlobalPosition);
            World.level.AddChild(prisoner);

            goal=Die;
        }
    }

    private void OnUnlock()
    {
        if(_lock!=null)
        {
            _lock=null;
            OnDamage(this,0,false);
        }

    }

    private void UpdateShake()
    {
        if(state==STATE.damage)
        {
            Vector2 offset=new Vector2
            (
                MathUtils.RandomRange(-shake,shake),
                MathUtils.RandomRange(-shake,shake)

            );
            animationController.Offset=offset;
            
            shake=Mathf.Max(shake*SHAKE_DECAY,SHAKE_MIN);
        }
        else if(animationController.Offset!=Vector2.Zero)
        {
            animationController.Offset=Vector2.Zero;
            shake=0f;
        }
    }

}

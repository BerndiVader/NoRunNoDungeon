using Godot;

public class LeapGoblin : MoveableMonster
{
    [Export] protected float ACTIVATION_DISTANCE=80f;
    [Export] protected float FIGHT_DISTANCE=32f;

    protected float currentDistanceSqrd;
    protected float currentMaxSpeed;

    private RayCast2D playerCast2D;
    private MonsterWeapon weapon;
    private CPUParticles2D aura;
    

    public override void _Ready()
    {
        base._Ready();
        currentDistanceSqrd=ACTIVATION_DISTANCE*ACTIVATION_DISTANCE;
        currentMaxSpeed=WALK_MAX_SPEED;

        animationPlayer=GetNode<AnimationPlayer>(nameof(AnimationPlayer));
        animationPlayer.Connect("animation_started",this,nameof(OnAnimationPlayerStarts));
        animationPlayer.Connect("animation_finished",this,nameof(OnAnimationPlayerEnded));

        playerCast2D=GetNode<RayCast2D>("PlayerCast");
        playerCast2D.Enabled=false;

        aura=GetNode<CPUParticles2D>("Aura");
        aura.Emitting=false;

        weapon=GetNode<MonsterWeapon>("KnifeMonster");
        weapon._Init();

        SetSpawnFacing();
        OnIdle();
    }

    public override void _PhysicsProcess(float delta)
    {
        base._PhysicsProcess(delta);
        goal(delta);
    }

    protected override void Idle(float delta)
    {
        if(DistanceSquaredToPlayer()<=currentDistanceSqrd&&!CanSeePlayer())
        {
            FacePlayer();
            velocity.y=-JUMP_SPEED*0.5f;
            jumping=true;
            OnStroll();
        }
        Navigation(delta);
    }

    protected override void Stroll(float delta)
    {
        bool follow=Player.instance.currentState!=Player.PLAYER_STATE.run;
        if(follow&&onFloor&&DistanceSquaredToPlayer()<=currentDistanceSqrd&&!FacingToPosition(Player.instance.GlobalPosition))
        {
            FacePlayer();
            velocity.y=-JUMP_SPEED*0.5f;
            jumping=true;
        }

        if(CanSeePlayer())
        {
            currentMaxSpeed=0f;
        }
        else
        {
            currentMaxSpeed=WALK_MAX_SPEED*0.5f;
        }

        if(onWall||(!jumping&&onFloor&&!rayCast2D.IsColliding()))
        {
            FlipH();
        }        

        Movement(delta,currentMaxSpeed,false);

    }

    protected override void Damage(float delta)
    {
        if(animationPlayer==null||!animationPlayer.IsPlaying())
        {
            if(health<=0f)
            {
                OnDie();
                return;
            }
            OnAttack(Player.instance);
        }
        Navigation(delta);
    }

    protected override void OnDamage(Node2D node=null,float amount=0f,bool overrideDestroyable=false)
    {
        if(state!=STATE.damage&&state!=STATE.die)
        {
            base.OnDamage(node,amount,overrideDestroyable);
            animationPlayer.Play("HIT");
        }
    }

    protected override void OnAttack(Player player=null)
    {
        if(state!=STATE.attack)
        {
            RestoreDamageCollision();
            currentMaxSpeed=WALK_MAX_SPEED;
            base.OnAttack(player);
            animationController.Play("stroll");
        }
    }

    protected override void OnFight(Player player=null)
    {
        if(state!=STATE.fight)
        {
            RestoreDamageCollision();
            currentMaxSpeed=0f;
            base.OnFight(player);
            animationController.Play("idle");
        }
    }

    protected override void OnIdle()
    {
        if(state!=STATE.idle)
        {
            RestoreDamageCollision();
            currentMaxSpeed=WALK_MAX_SPEED*0.5f;
            currentDistanceSqrd=ACTIVATION_DISTANCE*ACTIVATION_DISTANCE;
            base.OnIdle();
        }
    }    

    protected override void OnStroll()
    {
        if(state!=STATE.stroll)
        {
            RestoreDamageCollision();
            currentMaxSpeed=WALK_MAX_SPEED*0.5f;
            currentDistanceSqrd=ACTIVATION_DISTANCE*ACTIVATION_DISTANCE;
            base.OnStroll();
        }
    }

    protected override void OnPassanger(Player player=null)
    {
        if(state!=STATE.passanger)
        {
            RestoreDamageCollision();
            animationPlayer.Play("PASSANGER");
            base.OnPassanger(player);
        }
    }

    protected override void FlipH()
    {
        animationController.FlipH^=true;
        collisionController.Position=FlipX(collisionController.Position);
        staticBody.Position=FlipX(staticBody.Position);
        rayCast2D.Position=FlipX(rayCast2D.Position);
        rayCast2D.CastTo=FlipX(rayCast2D.CastTo);
        playerCast2D.Position=FlipX(playerCast2D.Position);
        playerCast2D.CastTo=FlipX(playerCast2D.CastTo);
        facing=Facing();
    }

    private bool CanSeePlayer()
    {
        return playerCast2D.IsColliding()
                &&playerCast2D.GetCollider() is Node collider
                &&collider.GetInstanceId()==Player.instance.GetInstanceId();
    }

}
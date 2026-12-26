using Godot;

public class LeapGoblin : MoveableMonster
{
    [Export] protected float STROLL_DISTANCE=80f;
    [Export] protected float FIGHT_DISTANCE=32f;

    protected float changeDistanceSqrd;
    protected float maxSpeed;

    private CPUParticles2D aura;
    private MonsterWeapon weapon;

    public override void _Ready()
    {
        base._Ready();

        changeDistanceSqrd=STROLL_DISTANCE*STROLL_DISTANCE;
        maxSpeed=WALK_MAX_SPEED;

        animationPlayer=GetNode<AnimationPlayer>(nameof(AnimationPlayer));
        animationPlayer.Connect("animation_started",this,nameof(OnAnimationPlayerStarts));
        animationPlayer.Connect("animation_finished",this,nameof(OnAnimationPlayerEnded));

        aura=GetNode<CPUParticles2D>("Aura");
        aura.Emitting=false;

        weapon=GetNode<MonsterWeapon>(nameof(MonsterWeapon));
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
        if(DistanceSquaredToPlayer()<=changeDistanceSqrd&&!CanSeeNode())
        {
            if(CanSeeNode(Player.instance))
            {
                FacePlayer();
                velocity.y=-JUMP_SPEED*0.5f;
                jumping=true;
                OnStroll();
            }
        }
        Navigation(delta);
    }

    protected override void Stroll(float delta)
    {
        bool playerOnFloor=Player.instance.IsOnFloor();
        bool playerInSight=CanSeeNode();
        bool playerReachable=CanSeeNode(Player.instance);

        if(onFloor&&!jumping&&!playerInSight&&CanLeapGap())
        {
            velocity.x=facing.x*OBSTACLE_JUMP_FORWARD_SPEED*1.75f;
            velocity.y=-OBSTACLE_JUMP_SPEED*0.85f;
            jumping=true;
        }
        else if(onFloor&&playerOnFloor&&rayCast2D.IsColliding()&&DistanceSquaredToPlayer()<=changeDistanceSqrd&&!FacingToPosition(Player.instance.GlobalPosition))
        {
            if(playerReachable)
            {
                FacePlayer();
            }
            else
            {
                OnIdle();
            }
        } 
        else if(onFloor&&!jumping&&!playerInSight&&CanReachObstacle())
        {
            velocity.x=facing.x*OBSTACLE_JUMP_FORWARD_SPEED;
            velocity.y=-OBSTACLE_JUMP_SPEED;
            jumping=true;
        }
        else if(!jumping&&(onWall||onFloor&&!rayCast2D.IsColliding()))
        {
            if(DistanceSquaredToPlayer()>changeDistanceSqrd)
            {
                if(MathUtils.RandBool())
                {
                    FlipH();
                }
                else
                {
                    velocity.x=facing.x*OBSTACLE_JUMP_FORWARD_SPEED*0.5f;
                    velocity.y=-OBSTACLE_JUMP_SPEED*0.5f;
                    jumping=true;                    
                }
            }
        }

        maxSpeed=jumping?OBSTACLE_JUMP_FORWARD_SPEED*1.5f:(playerInSight?0f:WALK_MAX_SPEED*0.5f);

        Movement(delta,maxSpeed,false);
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
            OnIdle();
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
            maxSpeed=WALK_MAX_SPEED;
            base.OnAttack(player);
            animationController.Play("stroll");
        }
    }

    protected override void OnFight(Player player=null)
    {
        if(state!=STATE.fight)
        {
            RestoreDamageCollision();
            maxSpeed=0f;
            base.OnFight(player);
            animationController.Play("idle");
        }
    }

    protected override void OnIdle()
    {
        if(state!=STATE.idle)
        {
            RestoreDamageCollision();
            maxSpeed=WALK_MAX_SPEED*0.5f;
            changeDistanceSqrd=STROLL_DISTANCE*STROLL_DISTANCE;
            base.OnIdle();
        }
    }    

    protected override void OnStroll()
    {
        if(state!=STATE.stroll)
        {
            RestoreDamageCollision();
            maxSpeed=WALK_MAX_SPEED*0.5f;
            changeDistanceSqrd=STROLL_DISTANCE*STROLL_DISTANCE;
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
        playerCast.Position=FlipX(playerCast.Position);
        playerCast.CastTo=FlipX(playerCast.CastTo);
        facing=Facing();
    }

    private bool CanLeapGap()
    {
        return !rayCast2D.IsColliding()&&(HasGroundAt(16f)||HasGroundAt(16f*2f));
    }

}
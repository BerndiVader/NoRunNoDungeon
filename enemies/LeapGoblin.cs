using Godot;

public class LeapGoblin : MoveableMonster
{
    [Export] protected float STROLL_DISTANCE=80f;
    [Export] protected float FIGHT_DISTANCE=32f;
    [Export] protected float OBSTACLE_HEIGHT=32f;

    protected float OBSTACLE_JUMP_SPEED=>Mathf.Sqrt(2f*GRAVITY*OBSTACLE_HEIGHT);
    [Export] protected float OBSTACLE_JUMP_FORWARD_SPEED=120f;

    protected float changeDistanceSqrd;
    protected float maxSpeed;

    private RayCast2D playerCast2D;
    private MonsterWeapon weapon;
    private CPUParticles2D aura;
    

    public override void _Ready()
    {
        base._Ready();
        changeDistanceSqrd=STROLL_DISTANCE*STROLL_DISTANCE;
        maxSpeed=WALK_MAX_SPEED;

        animationPlayer=GetNode<AnimationPlayer>(nameof(AnimationPlayer));
        animationPlayer.Connect("animation_started",this,nameof(OnAnimationPlayerStarts));
        animationPlayer.Connect("animation_finished",this,nameof(OnAnimationPlayerEnded));

        playerCast2D=GetNode<RayCast2D>("PlayerCast");
        playerCast2D.Enabled=true;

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
        if(DistanceSquaredToPlayer()<=changeDistanceSqrd&&!CanSeePlayer())
        {
            if(CanSeePlayer(true))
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
        bool playerInSight=CanSeePlayer();
        bool playerReachable=CanSeePlayer(true);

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
        playerCast2D.Position=FlipX(playerCast2D.Position);
        playerCast2D.CastTo=FlipX(playerCast2D.CastTo);
        facing=Facing();
    }

    private bool CanSeePlayer(bool ignore=false)
    {
        if(!ignore)
        {
            return playerCast2D.IsColliding()&&playerCast2D.GetCollider() is Player;
        }

        Vector2 origin=playerCast2D.CastTo;
        playerCast2D.CastTo=playerCast2D.ToLocal(Player.instance.GlobalPosition);
        playerCast2D.ForceRaycastUpdate();
        bool reachable=playerCast2D.GetCollider() is Player;
        playerCast2D.CastTo=origin;
        playerCast2D.ForceRaycastUpdate();
        return reachable;
    }

    private bool CanReachObstacle()
    {
        if(!playerCast2D.IsColliding()
            ||!(playerCast2D.GetCollider() is Node2D collider)
            ||collider.GlobalPosition.DistanceSquaredTo(GlobalPosition)<=16f*16f)
        {
            return false;
        }

        Vector2 origin=playerCast2D.Position;
        playerCast2D.Position=new Vector2(origin.x,-(OBSTACLE_HEIGHT+4f));
        playerCast2D.ForceRaycastUpdate();
        bool clear=!playerCast2D.IsColliding();
        playerCast2D.Position=origin;
        playerCast2D.ForceRaycastUpdate();
        return clear;
    }

    private bool CanLeapGap()
    {
        return !rayCast2D.IsColliding()&&(GroundAt(16f)||GroundAt(16f*2f));
    }

    private bool GroundAt(float offsetX)
    {
        Vector2 origin=rayCast2D.Position;
        rayCast2D.Position=new Vector2(origin.x+Mathf.Sign(origin.x)*offsetX,origin.y);
        rayCast2D.ForceRaycastUpdate();
        bool ground=rayCast2D.IsColliding();
        rayCast2D.Position=origin;
        rayCast2D.ForceRaycastUpdate();
        return ground;
    }

}
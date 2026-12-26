using Godot;
using System;
using System.Collections.Generic;

public class Player : KinematicBody2D
{
    public static Player instance;
    private const string ANIM_RUN="RUN";
    private const string ANIM_JUMP="HIT";
    private const string ANIM_IDLE="IDLE";
    private static int LIVES;
    public static int Lives() => LIVES;

    private static readonly AudioStream sfxJump=ResourceLoader.Load<AudioStream>("res://sounds/ingame/12_Player_Movement_SFX/30_Jump_03.wav");
    private static readonly AudioStream sfxDoubleJump=ResourceLoader.Load<AudioStream>("res://sounds/ingame/12_Player_Movement_SFX/42_Cling_climb_03.wav");
    private static readonly AudioStream sfxLanding=ResourceLoader.Load<AudioStream>("res://sounds/ingame/12_Player_Movement_SFX/45_Landing_01.wav");
    private static readonly AudioStream sfxDash=ResourceLoader.Load<AudioStream>("res://sounds/ingame/15_human_dash_2.wav");
    private static readonly AudioStream sfxBubble=ResourceLoader.Load<AudioStream>("res://sounds/ingame/bubble.wav");
    private static readonly AudioStream sfxBlubb=ResourceLoader.Load<AudioStream>("res://sounds/ingame/blubb.wav");

    public static void Lives(int amount,bool set=false)
    {
        if(!set)
        {
            LIVES=(int)MathUtils.MinMax(0,ResourceUtils.PLAYER_LIVES_MAX,LIVES+amount);
        }
        else
        {
            LIVES=(int)MathUtils.MinMax(0,ResourceUtils.PLAYER_LIVES_MAX,amount);
        }

        if(IsInstanceValid(HUD.instance))
        {
            HUD.instance.UpdateLives();
        }

    }

    public struct Floatload
    {
        public float FLOAT_GRAVITY_SCALE;
        public float FLOAT_JUMP_SCALE;
        public float FLOAT_MAX_FALL_SPEED;
        public float FLOAT_MOVE_MODIFIER;
        public float FLOAT_CARRY_FACTOR;
    }

    public struct Input
    {
        public bool Left;
        public bool Right;
        public bool Down;
        public bool Up;
        public bool Jump;
        public bool Attack;
        public bool JustAttack;
        public bool Interact;
        public bool JustInteract;
        public bool JustAccept;
        public bool JustJump;
        public bool JustLeft;
        public bool JustRight;
        public bool JustUp;
        public bool JustDown;

        public void Update()
        {
            Left=World.instance.input.Left();
            Right=World.instance.input.Right();
            Up=World.instance.input.Up();
            Down=World.instance.input.Down();
            JustLeft=World.instance.input.JustLeft();
            JustRight=World.instance.input.JustRight();
            JustUp=World.instance.input.JustUp();
            JustDown=World.instance.input.JustDown();

            Jump=World.instance.input.Jump();
            Attack=World.instance.input.Attack();
            Interact=World.instance.input.Change();
            JustAccept=World.instance.input.JustAccept();
            JustJump=World.instance.input.JustJump();
            JustAttack=World.instance.input.JustAttack();
            JustInteract=World.instance.input.JustChange();
        }
    }

    public enum PLAYER_STATE
    {
        idle,
        run,
        jump,
        fall,
        attack,
        dash,
        teleport,
        floating,
        half_floating,
        unkown
    }

    [Export] private float GRAVITY=700f;
    [Export] private float WALK_FORCE=1600f;
    [Export] private float WALK_MAX_SPEED=119f;
    [Export] private float STOP_FORCE=1600f;
    [Export] private float JUMP_SPEED=220f;
    [Export] private float JUMP_MAX_AIRBORNE_TIME=0.2f;

    [Export] private float DASH_FORCE=3000f;
    [Export] private float DASH_DURATION=0.20f;
    [Export] private float DASH_COOLDOWN=1f;
    [Export] private float DASH_MAX_SPEED=500f;

    [Export] private float DOUBLE_TAP_TIME=300f;

    private float FLOAT_GRAVITY_SCALE=0.2f;
    private float FLOAT_JUMP_SCALE=0.8f;
    private float FLOAT_MAX_FALL_SPEED=40f;
    private float FLOAT_MOVE_MODIFIER=0.5f;
    private float FLOAT_CARRY_FACTOR=0.5f;
    private Vector2 FLOAT_SURFACE_GLOBALPOS=-Vector2.One;

    private int floatAreaCount=0;
    public bool Floating=>floatAreaCount>0;

    private readonly float GROUND_CARRY_FACTOR=1f;

    public bool FacingLeft=>animationController.FlipH;

    private Vector2 velocity=Vector2.Zero;
    public Vector2 Velocity=>velocity;
    private float onAirTime=100f;
    private bool jumping=false;
    private bool doubleJump=false;
    private bool justJumped=false;
    private readonly Vector2 SNAP=new Vector2(0f,4f);
    private Vector2 lastVelocity=Vector2.Zero;
    private Vector2 lastPosition=Vector2.Zero;
    private Vector2 FORCE;
    private Vector2 platformSpeed=Vector2.Zero;
    private Vector2 levelDirection=Vector2.Zero;
    private float levelSpeed=0f;

    public float SpeedModifier=1f;
    public float JumpModifier=1f;

    public float dashTime=0f;
    private float dashCooldown=0f;
    private int dashDirection=0;
    private float dashLeftTap=-1f;
    private float dashRightTap=-1f;
    public bool DashDenied=false;

    private bool onTeleport=false;

    public Input input=new Input();

    public Inventory inventory;

    private AnimatedSprite animationController;
    public AnimatedSprite AnimationController=>animationController;
    private CollisionPolygon2D collisionShape;
    public CollisionPolygon2D CollisionShape=>collisionShape;
    private CPUParticles2D airParticles;
    private JumpParticles jumpParticles;
    private ShaderMaterial motionTrails;
    private Weapon weapon=null;
    private PhysicsBlockExt load=null;

    public static readonly List<WeakReference<Buff>>buffs=new List<WeakReference<Buff>>();
    public PLAYER_STATE currentState=PLAYER_STATE.unkown;
    public PLAYER_STATE lastState=PLAYER_STATE.unkown;

    public Player() : base()
    {
        instance=this;
        inventory=new Inventory();
    }

    public void SoftReset()
    {
        airParticles.Emitting=false;
        jumpParticles.Stop();
        Position=World.instance.renderer.ToLocal(World.level.startingPoint);
    }

    public override void _Draw()
    {
        if(ResourceUtils.DEBUG_EXT)
        {
            DrawSetTransform(Vector2.Zero,0f,new Vector2(0.25f,0.25f));
            DrawString(
                HUD.instance.GetFont("font"),
                new Vector2(-10f,-40f),
                $"{platformSpeed}"
            );
        }
    }

    public override void _Ready()
    {
        Position=World.instance.renderer.ToLocal(World.level.startingPoint);
        
        if(GameSettings.current.Usage!=Viewport.UsageEnum.Usage3d)
        {
            GetNode<Light2D>(nameof(Light2D)).QueueFree();
        }
        else if(!GameSettings.current.Light)
        {
            Light2D light=GetNodeOrNull<Light2D>(nameof(Light2D));
            light?.QueueFree();
        }

        collisionShape=GetNode<CollisionPolygon2D>(nameof(CollisionPolygon2D));
        animationController=GetNode<AnimatedSprite>(nameof(AnimatedSprite));

        motionTrails=(ShaderMaterial)animationController.Material;

        airParticles=GetNode<CPUParticles2D>(nameof(airParticles));
        airParticles.Emitting=false;
        jumpParticles=ResourceUtils.particles[(int)PARTICLES.JUMP].Instance<JumpParticles>();
        AddChild(jumpParticles);
        jumpParticles.Stop();

        AddToGroup(GROUPS.PLAYERS.ToString());
        ZIndex=2;

        AddUserSignal(STATE.damage.ToString());
        Connect(STATE.damage.ToString(),this,nameof(OnDamage));

        FORCE=new Vector2(0f,GRAVITY);
        lastPosition=GlobalPosition;
    }

    public override void _PhysicsProcess(float delta)
    {
        if(World.state<=Gamestate.DIEING||onTeleport)
        {
            return;
        }
        
        UpdatePlayerState();

        if(currentState==PLAYER_STATE.floating||load!=null)
        {
            ActivateWeapon(false);
        }
        else if(load==null)
        {
            ActivateWeapon(true);
        }

        if(ResourceUtils.DEBUG_EXT)
        {
            Update();
        }
       
        Vector2 force=FORCE;
        float slopeAngle=0f;

        float speedModifier=SpeedModifier*(Floating?FLOAT_MOVE_MODIFIER:1f);

        if(Floating)
        {
            force.y*=FLOAT_GRAVITY_SCALE;
        }

        float friction=1f;
        levelDirection=World.level.direction;
        levelSpeed=World.level.speed;
        
        if(levelSpeed!=0f&&levelDirection.x!=0f)
        {
            friction=36f/levelSpeed;
        }

        if(airParticles.Emitting||jumpParticles.Emitting)
        {
            airParticles.Direction=jumpParticles.Direction=levelDirection;
            airParticles.InitialVelocity=jumpParticles.InitialVelocity=levelSpeed*levelDirection.Length();
        }
        
        if(input.JustAttack&&weapon!=null&&weapon.Visible)
        {
            weapon.Attack();
        }

        (bool dashLeft,bool dashRight)=UpdateDash();
        HandleDash(dashLeft,dashRight);
        ApplyDash(ref force,delta);

        input.Update();
        if(input.Left)
        {
            PlayerCamera.instance.direction=PlayerCamera.DIRECTION.LEFT;
            animationController.FlipH=true;

            if(!dashLeft)
            {
                float maxSpeed=(levelDirection.x>0f)?WALK_MAX_SPEED*friction:WALK_MAX_SPEED;
                maxSpeed*=speedModifier;
            
                if(velocity.x>-maxSpeed)
                {
                    force.x-=WALK_FORCE*speedModifier;
                }
                else if(dashTime<=0f)
                {
                    velocity.x=-maxSpeed;
                }
            }
            
        }
        else if(input.Right)
        {
            PlayerCamera.instance.direction=PlayerCamera.DIRECTION.RIGHT;
            animationController.FlipH=false;

            if(!dashRight)
            {
                float maxSpeed=(levelDirection.x<0f)?WALK_MAX_SPEED*friction:WALK_MAX_SPEED;
                maxSpeed*=speedModifier;

                if(velocity.x<maxSpeed)
                {
                    force.x+=WALK_FORCE*speedModifier;
                }
                else if(dashTime<=0f)
                {
                    velocity.x=maxSpeed;
                }
            }

        }
        else
        {
            PlayerCamera.instance.direction=PlayerCamera.DIRECTION.NONE;
            if(friction!=1f)
            {
                animationController.FlipH=levelDirection!=Vector2.Left;
            }

            float xlength=Mathf.Abs(velocity.x)-STOP_FORCE*speedModifier*delta;
            velocity.x=(xlength>0f?xlength:0f)*Mathf.Sign(velocity.x);
        }

        velocity+=force*delta;

        if(Floating&&velocity.y>FLOAT_MAX_FALL_SPEED) velocity.y=FLOAT_MAX_FALL_SPEED;
        if(dashDirection==0) velocity.x=Mathf.Min(Mathf.Abs(velocity.x),WALK_MAX_SPEED*speedModifier)*Mathf.Sign(velocity.x);

        if(justJumped)
        {
            SpawnDust(Dust.TYPE.JUMP,animationController.FlipH);
            Translate(velocity*delta);
            justJumped=false;
        }
        else
        {
            Vector2 carry=Vector2.Zero;
            if(Floating)
            {
                carry+=levelDirection*levelSpeed*FLOAT_CARRY_FACTOR;
            }

            if(levelSpeed==0f||levelDirection==Vector2.Zero)
            {
                if(platformSpeed.x!=0f)
                {
                    carry.x+=platformSpeed.x;
                    carry+=levelDirection*levelSpeed*GROUND_CARRY_FACTOR;
                }
            }

            velocity=MoveAndSlideWithSnap(velocity+carry,jumping?Vector2.Zero:SNAP,Vector2.Up,false,4,0.785398f,true)-carry;
        }
        
        Vector2 motVel=(velocity-(levelDirection*levelSpeed))*1.2f;
        if(motVel==Vector2.Zero)
        {
            motVel=levelDirection*levelSpeed*-1.4f;
        }

        motionTrails.SetShaderParam("velocity",Floating?Vector2.Zero:motVel);
        motionTrails.SetShaderParam("flip",animationController.FlipH);

        int collides=GetSlideCount();
        bool onSlope=false;
        bool onCeiling=IsOnCeiling();
        bool onFloor=IsOnFloor();
        platformSpeed=Vector2.Zero;

        if(input.JustAccept)
        {
            if(load==null)
            {
                Vector2 from=GlobalPosition;
                Vector2 to=from+new Vector2(FacingLeft?-8f:8f,0f);
                Godot.Collections.Dictionary hit=GetWorld2d().DirectSpaceState.IntersectRay
                (
                    from,
                    to,
                    new Godot.Collections.Array(this),
                    (uint)PHYSICS_LAYER.COLLIDEABLE
                );

                if(hit.Count>0)
                {
                    if(hit["collider"] is PhysicsBlockExt crate)
                    {
                        if(crate.Carry() is PhysicsBlockExt block)
                        {
                            load=block;
                            load.Position=new Vector2(0f,-10f);
                            ActivateWeapon(false);
                            CallDeferred("add_child",load);
                        }
                    }
                }
            }
            else
            {
                Vector2 dir=FacingLeft?Vector2.Left:Vector2.Right;
                Vector2 target=GlobalPosition+dir*16f+new Vector2(0f,-load.Size.y*0.5f);                

                RectangleShape2D shape=new RectangleShape2D{Extents=load.Size*0.5f*0.95f};
                Physics2DShapeQueryParameters query=new Physics2DShapeQueryParameters
                {
                    Transform=new Transform2D(0f,target),
                    CollisionLayer=(uint)
                    (
                        PHYSICS_LAYER.COLLIDEABLE|
                        PHYSICS_LAYER.DESTROYABLES|
                        PHYSICS_LAYER.ENEMIE|
                        PHYSICS_LAYER.OBSTACLE|
                        PHYSICS_LAYER.PLATFORM|
                        PHYSICS_LAYER.LEVEL
                    ),
                    Exclude=new Godot.Collections.Array(this)

                };
                query.SetShape(shape);
                Godot.Collections.Array hits=GetWorld2d().DirectSpaceState.IntersectShape(query);
                if(hits.Count==0)
                {
                    RemoveChild(load);
                    load.Place(World.level.ToLocal(target));
                    load=null;
                    ActivateWeapon(currentState!=PLAYER_STATE.floating);
                }
            }

        }

        if(collides>0)
        {
            float diff=GlobalPosition.y-lastPosition.y;
            bool squeezed=Mathf.Abs(velocity.y)>200f&&diff==0f;
            if(squeezed)
            {
                OnDamage();
                return;
            }

            for(int i=0;i<collides;i++)
            {
                KinematicCollision2D collision=GetSlideCollision(i);

                if(dashTime>0f&&collision.Collider.HasUserSignal("push"))
                {
                    if(Mathf.Abs(collision.Normal.x)>Mathf.Abs(collision.Normal.y))
                    {
                        collision.Collider.EmitSignal("push",dashDirection*DASH_MAX_SPEED*0.5f);
                        dashTime=0f;
                    }
                }

                slopeAngle=collision.Normal.AngleTo(Vector2.Up);
                float sa=Mathf.Abs(slopeAngle);
                onSlope|=(sa>0.785297f&&sa<1.35f);

                if(!jumping&&slopeAngle==0f&&collision.Collider.HasUserSignal(STATE.passanger.ToString()))
                {
                    collision.Collider.EmitSignal(STATE.passanger.ToString(),this);
                    justJumped=jumping=true;
                }
                
                if(sa<0.785f)
                {
                    IRideable rideable=collision.Collider as IRideable??(collision.Collider as StaticBody2D)?.GetParent() as IRideable;
                    if(rideable?.RidingPlatform!=null)
                    {
                        platformSpeed=rideable.RidingPlatform.Velocity;
                    }
                }
            }

        }

        if(jumping)
        {
            if(input.Down)
            {
                velocity.y*=0.92f;
            }
            if(Floating)
            {
                velocity.y*=FLOAT_JUMP_SCALE;
            }
            if(velocity.y>=0f)
            {
                doubleJump=jumping=false;
                jumpParticles.Emitting=false;
            }
            else if(input.JustJump&&(!doubleJump||Floating))
            {
                doubleJump=true;
                ApplyJump();
                if(!Floating)
                {
                    jumpParticles.Start(animationController.FlipH);
                    Renderer.instance.PlaySfx(sfxDoubleJump,GlobalPosition);
                    SpawnDust(Dust.TYPE.JUMP,animationController.FlipH,true,-1f);
                }
            }
        }
        else if(input.JustJump&&(!jumping&&onAirTime<JUMP_MAX_AIRBORNE_TIME*JumpModifier||Floating))
        {
            if(onSlope)
            {
                if(slopeAngle<0f)
                {
                    velocity.x+=50f;
                }
                else if(slopeAngle<1f) 
                {
                    velocity.x-=50f;
                }
            }
            ApplyJump();
            velocity+=platformSpeed;
            justJumped=jumping=true;
            Renderer.instance.PlaySfx(sfxJump,GlobalPosition);
        }

        if(onCeiling) 
        {
            if(lastVelocity.y<-150f) Renderer.instance.Shake(Mathf.Abs(lastVelocity.y*0.004f));
        }

        if(onFloor||onSlope)
        {
            if(airParticles.Emitting)
            {
                SpawnDust(Dust.TYPE.FALL);
                Renderer.instance.PlaySfx(sfxLanding,GlobalPosition);
                airParticles.Emitting=false;
            }

            if(lastVelocity.y>300f) 
            {
                Renderer.instance.Shake(lastVelocity.y*0.004f);
            }
            onAirTime=0f;
        }
        else if(!airParticles.Emitting)
        {
            airParticles.Restart();
        }

        onAirTime+=delta;

        if(World.state==Gamestate.RUNNING)
        {
            Vector2 offset=World.RESOLUTION;
            if(PlayerCamera.instance.Zoom.x>1f)
            {
                offset*=PlayerCamera.instance.Zoom.x;
            }
            if(Position.x<-30f||Position.y<-60f||Position.x>offset.x+30f||Position.y>offset.y+60f)
            {
                if(World.state!=Gamestate.RUNNING_FREECAM&&World.level.speed!=0f)
                {
                    OnDamage();
                }
            }
        }

        UpdateAnimation(onFloor,friction);

        lastPosition=GlobalPosition;
        lastVelocity=velocity;
    }

    public void EquipWeapon(PackedScene packed)
    {
        if(IsInstanceValid(weapon)&&weapon.IsInsideTree())
        {
            RemoveChild(weapon);
            weapon.QueueFree();
        }

        weapon=packed.Instance<Weapon>();
        if(IsInstanceValid(weapon))
        {
            AddChild(weapon);
        }
    }

    public void UnequipWeapon()
    {
        if(weapon!=null)
        {
            RemoveChild(weapon);
            weapon.QueueFree();
            weapon=null;
        }
    }

    public bool HasWeapon()
    {
        return weapon!=null;
    }

    public void ActivateWeapon(bool state)
    {
        if(weapon!=null)
        {
            weapon.Visible=state;
        }
    }

    private void OnDamage(Node2D damager=null,float amount=1f,bool ignore=false)
    {
        if(World.state!=Gamestate.DIEING)
        {
            PlayerCamera.instance.SmoothingSpeed=0f;
            World.instance.SetGamestate(Gamestate.DIEING);

            PlayerDie effect=PlayerDie.Create();
            effect.Position=World.level.ToLocal(GlobalPosition);
            effect.flip=animationController.FlipH;
            Position=new Vector2(0f,-100f);
            World.level.AddChild(effect);
            LIVES--;
            PlayerDieEffect.Create();
        }
    }

    public void Die()
    {
        if(LIVES>0)
        {
            World.instance.CallDeferred(nameof(World.instance.RestartLevel),true);
            PlayerCamera.instance.ResetSmoothingSpeed();
        }
        else
        {
            World.instance.CallDeferred(nameof(World.ChangeScene),ResourceUtils.intro);
        }
    }

    private void UpdateAnimation(bool onFloor,float friction)
    {
        if(dashTime>0f)
        {
            animationController.Play(ANIM_RUN);
        }
        else if(!onFloor&&velocity.y<0f)
        {
            animationController.Play(ANIM_JUMP);
        }
        else if(!onFloor&&velocity.y>0f)
        {
            animationController.Play(ANIM_RUN);
        }
        else if(Mathf.Abs(velocity.x)>5f)
        {
            animationController.Play(ANIM_RUN);
        }
        else
        {
            animationController.Play(friction==1f?ANIM_IDLE:ANIM_RUN);
        }
    }

    public void SetFloating(bool floating,Floatload? load=null,Vector2? surface=null)
    {
        if(floatAreaCount==0)
        {
            Splash splash=Splash.Create();
            splash.Position=World.level.ToLocal(GlobalPosition);
            World.level.AddChild(splash);
            Renderer.instance.PlaySfx(sfxBubble,GlobalPosition,5f);
        }
        floatAreaCount=Mathf.Max(0,floatAreaCount+(floating?1:-1));
        if(load.HasValue)
        {
            Floatload l=load.Value;
            FLOAT_CARRY_FACTOR=l.FLOAT_CARRY_FACTOR;
            FLOAT_GRAVITY_SCALE=l.FLOAT_GRAVITY_SCALE;
            FLOAT_JUMP_SCALE=l.FLOAT_JUMP_SCALE;
            FLOAT_MAX_FALL_SPEED=l.FLOAT_MAX_FALL_SPEED;
            FLOAT_MOVE_MODIFIER=l.FLOAT_MOVE_MODIFIER;
        }
        if(surface.HasValue)
        {
            FLOAT_SURFACE_GLOBALPOS=surface.Value;
        }
        else
        {
            FLOAT_SURFACE_GLOBALPOS=-Vector2.One;
        }

    }

    private void UpdatePlayerState()
    {
        if(weapon!=null&&weapon.IsAttacking())
        {
            SetPlayerState(PLAYER_STATE.attack);
        }
        else if(Floating) 
        {
            float y=FLOAT_SURFACE_GLOBALPOS.y-GlobalPosition.y;
            if(y>8)
            {
                SetPlayerState(PLAYER_STATE.half_floating);
            }
            else
            {
                SetPlayerState(PLAYER_STATE.floating);
            }
        }
        else if(dashDirection!=0)
        {
            SetPlayerState(PLAYER_STATE.dash);
        }
        else if(input.Left||input.Right)
        {
            SetPlayerState(PLAYER_STATE.run);
        }
        else if(jumping)
        {
            SetPlayerState(PLAYER_STATE.jump);
        }
        else if(airParticles.Emitting)
        {
            SetPlayerState(PLAYER_STATE.fall);
        }
        else
        {
            SetPlayerState(PLAYER_STATE.idle);
        }
    }

    private void SetPlayerState(PLAYER_STATE state)
    {
        if(currentState!=state)
        {
            lastState=currentState;
            currentState=state;
        }
    }

    private (bool dashLeft,bool dashRight) UpdateDash()
    {
        float max=DASH_COOLDOWN+DASH_DURATION;
        float value=Mathf.Clamp(dashCooldown,0f,max);
        HUD.instance.UpdateDash(100f*(1f-(value/max)));

        bool dashLeft=false;
        bool dashRight=false;

        if(Floating||DashDenied)
        {
            return(dashLeft,dashRight);
        }

        if(input.JustLeft)
        {
            SpawnDust(Dust.TYPE.RUN,true);
            float now=Time.GetTicksMsec();
            if(dashLeftTap>0f&&now-dashLeftTap<DOUBLE_TAP_TIME)
            {
                dashLeft=true;
                dashLeftTap=-1f;
            }
            else
            {
                dashLeftTap=now;
            }
        }
        else if(input.JustRight)
        {
            SpawnDust(Dust.TYPE.RUN);
            float now=Time.GetTicksMsec();
            if(dashRightTap>0f&&now-dashRightTap<DOUBLE_TAP_TIME)
            {
                dashRight=true;
                dashRightTap=-1f;
            }
            else
            {
                dashRightTap=now;
            }
        }
        return(dashLeft,dashRight);
    }

    private void HandleDash(bool dashLeft,bool dashRight)
    {
        if(dashLeft&&dashCooldown<=0f&&dashTime<=0f)
        {
            dashDirection=-1;
            dashTime=DASH_DURATION;
            dashCooldown=DASH_COOLDOWN+DASH_DURATION;
            Renderer.instance.PlaySfx(sfxDash,GlobalPosition);
        }
        else if(dashRight&&dashCooldown<=0f&&dashTime<=0f)
        {
            dashDirection=1;
            dashTime=DASH_DURATION;
            dashCooldown=DASH_COOLDOWN+DASH_DURATION;
            Renderer.instance.PlaySfx(sfxDash,GlobalPosition);
        }
    }

    private void ApplyDash(ref Vector2 force,float delta)
    {
        if(dashTime>0f)
        {
            animationController.FlipH=dashDirection==-1;
            jumpParticles.Start(animationController.FlipH);
            force.x=dashDirection*DASH_FORCE;
            velocity.x=Mathf.Clamp(velocity.x,-DASH_MAX_SPEED,DASH_MAX_SPEED);
            velocity.y=0f;
            dashTime-=delta;
        }
        else
        {
            jumpParticles.Emitting=doubleJump;
            dashDirection=0;
        }

        if(dashCooldown>0f)
        {
            dashCooldown-=delta;
        }
    }

    public void ApplyJump(bool ignore=false,Vector2? modifier=null)
    {
        if(!ignore&&!modifier.HasValue)
        {
            float value=JUMP_SPEED*JumpModifier-(levelDirection.y*levelSpeed);
            velocity.y=-value;
        }
        else if(modifier.HasValue)
        {
            float value=JUMP_SPEED*modifier.Value.y-(levelDirection.y*levelSpeed);
            velocity.y=-value;
        }
        else
        {
            velocity.y=-JUMP_SPEED;
        }
        if(Floating)
        {
            Renderer.instance.PlaySfx(sfxBlubb,GlobalPosition,-20f);
        }
    }

    private void SpawnDust(Dust.TYPE type,bool flipH=false,bool flipV=false,float offset=1f,bool ignorefloating=false)
    {
        if(ignorefloating||!Floating)
        {
            Dust dust=ResourceUtils.dust.Instance<Dust>();
            dust.Position=World.level.ToLocal(airParticles.GlobalPosition);
            dust.type=type;
            dust.FlipH=flipH;
            dust.FlipV=flipV;
            dust.Offset*=offset;
            World.level.AddChild(dust);
        }
    }
 
    public void Teleport(bool teleport)
    {
        onTeleport=teleport;
        Visible=teleport==false;
        SetPlayerState(PLAYER_STATE.teleport);
    }

    public bool Teleport()
    {
        return onTeleport;
    }

    public (PLAYER_STATE,PLAYER_STATE) PlayerStates()
    {
        return (currentState,lastState);
    }

    public void ClearBuffs()
    {
        foreach(WeakReference<Buff>weak in buffs)
        {
            if(weak.TryGetTarget(out Buff target))
            {
                if(IsInstanceValid(target)&&!target.IsQueuedForDeletion()&&target.IsInsideTree())
                {
                    target.CallDeferred("queue_free");
                }
            }
        }
        buffs.Clear();        
    }

    public Buff FindBuff(Buff buff)
    {
        foreach(WeakReference<Buff>weak in buffs)
        {
            if(weak.TryGetTarget(out Buff target))
            {
                if(IsInstanceValid(target)&&target.IsInsideTree()&&target.GetClass()==buff.GetClass())
                {
                    return target;
                }
            }
        }
        return null;
    }

    public void RemoveBuff(WeakReference<Buff>weak)
    {
        buffs.Remove(weak);
    }

    public override void _ExitTree()
    {
        load?.QueueFree();
        if(instance==this)
        {
            instance=null;
        }
    }

}

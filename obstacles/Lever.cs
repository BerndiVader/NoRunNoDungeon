using Godot;
using System;

[Tool]
public class Lever : Node2D
{
    private static readonly AudioStream SFX=ResourceLoader.Load<AudioStream>("res://sounds/ingame/01_chest_open_4.wav");
    private AudioStreamPlayer2D sfxPlayer;
    private VisibilityNotifier2D notifier2D;

    [Export] private string SWITCH_ID="";
    [Export] private bool ONE_TIME=false;

    private bool active=false;
    private bool used=false;

    private Tween tween;
    private Area2D area2D;

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        SetProcess(false);
        SetProcessInput(false);

        if(Engine.EditorHint)
        {
            if(string.IsNullOrEmpty(SWITCH_ID))
            {
                SWITCH_ID=Guid.NewGuid().ToString();
                PropertyListChangedNotify();
            }
            return;
        }

        notifier2D=new VisibilityNotifier2D();
        notifier2D.Connect("screen_exited",World.instance,nameof(World.OnObjectExitedScreen),new Godot.Collections.Array(this));
        AddChild(notifier2D);

        sfxPlayer=GetNode<AudioStreamPlayer2D>(nameof(AudioStreamPlayer2D));
        sfxPlayer.Stream=SFX;

        area2D=GetNode<Area2D>(nameof(Area2D));
        area2D.Connect("body_entered",this,nameof(OnBodyEntered));
        area2D.Connect("body_exited",this,nameof(OnBodyExited));
        
        tween=GetNode<Tween>(nameof(Tween));
    }

    public override void _PhysicsProcess(float delta)
    {
        if(!tween.IsActive()&&Player.instance.input.JustInteract)
        {
            if(ONE_TIME&&used)
            {
                SetPhysicsProcess(false);
                return;
            }
            Interact();
            used=true;
        }
    }

    private void Interact()
    {
        sfxPlayer.Play();
        area2D.RotationDegrees=-40f;
        tween.InterpolateProperty(area2D,"rotation_degrees",-40f,40f,0.3f, Tween.TransitionType.Sine,Tween.EaseType.InOut);
        tween.InterpolateProperty(area2D,"rotation_degrees",40f,-40f,0.3f, Tween.TransitionType.Sine,Tween.EaseType.InOut,0.3f);
        tween.Start();
        GetTree().CallGroup(GROUPS.SWITCHABLES.ToString(),nameof(ISwitchable.SwitchCall),SWITCH_ID);
    }

    private void OnBodyEntered(Node node)
    {
        if(!active&&node is Player)
        {
            if(ONE_TIME&&used)
            {
                return;
            }
            active=true;
            SetPhysicsProcess(active);
        }
    }

    private void OnBodyExited(Node node)
    {
        if(active&&node is Player)
        {
            active=false;
            SetPhysicsProcess(active);
        }
    }

}

using Godot;
using System;

public class LevelControlTimer : Node,ISwitchable
{
    public static readonly PackedScene COUNT_EFFECT=ResourceLoader.Load<PackedScene>("res://particles/SettingsEffect.tscn");

    private readonly float TIME;
    
    private int current,last;
    private string switchID="";

    private SceneTreeTimer timer;
    private readonly Settings settings;

    public LevelControlTimer():base() {}

    public LevelControlTimer(float time, Settings settings,string id):base()
    {
        TIME=time;
        switchID=id;
        this.settings=settings;

        if(switchID!="")
        {
            AddToGroup(GROUPS.SWITCHABLES.ToString());
        }
    }
    public override void _Ready()
    {
        SetProcess(false);
        SetProcessInput(false);
        if(TIME>0)
        {
            timer=GetTree().CreateTimer(TIME,false);
            timer.Connect("timeout",this,nameof(Timeout));
            current=last=(int)timer.TimeLeft;
        }
        else
        {
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(float delta)
    {
        if(World.level.settings.restoreCalled||settings.restoreCalled)
        {
            SetPhysicsProcess(false);
            CallDeferred("queue_free");
            return;
        }

        current=(int)timer.TimeLeft;
        if(current<last)
        {
            last=current;
            if(current<5)
            {
                SettingsEffect count=COUNT_EFFECT.Instance<SettingsEffect>();
                count.chr=(int)(current+1).ToString()[0];
                World.instance.renderer.AddChild(count);
            }
        }
    }

    private void Timeout()
    {
        if(World.level.settings.restoreCalled||settings.restoreCalled)
        {
            SetPhysicsProcess(false);
            CallDeferred("queue_free");
            return;
        }

        SettingsEffect count=COUNT_EFFECT.Instance<SettingsEffect>();
        count.chr="0"[0];
        World.instance.renderer.AddChild(count);

        if(settings.restoreToDefault)
        {
            World.level.DEFAULT_SETTING.Restore();
        }
        else
        {
            World.level.settings.Restore();
        }
        
        CallDeferred("queue_free");
    }

    public void SwitchCall(string id)
    {
        if(id==switchID)
        {
            if(World.level.settings.restoreCalled||settings.restoreCalled)
            {
                SetPhysicsProcess(false);
                CallDeferred("queue_free");
                return;
            }

            SettingsEffect count=COUNT_EFFECT.Instance<SettingsEffect>();
            count.chr=">"[0];
            World.instance.renderer.AddChild(count);

            if(settings.restoreToDefault)
            {
                World.level.DEFAULT_SETTING.Restore();
            }
            else
            {
                World.level.settings.Restore();
            }
            switchID="";
            CallDeferred("queue_free");
        }
    }
}

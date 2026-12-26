using Godot;
using System;

public class Background : ParallaxBackground
{
    public override void _Ready()
    {
        ScrollIgnoreCameraZoom=true;
    }

    public override void _PhysicsProcess(float delta) 
    {
        Vector2 speed=World.level!=null?World.level.direction*(World.level.speed*0.5f):Vector2.Zero;
        foreach(Node child in GetChildren())
        {
            if(child is ParallaxLayer layer)
            {
                Vector2 o=layer.MotionOffset+speed*layer.MotionScale*delta;
                layer.MotionOffset=new Vector2(Mathf.Wrap(o.x,0f,layer.MotionMirroring.x),Mathf.Wrap(o.y,0f,layer.MotionMirroring.y));
            }
        }
    }
}

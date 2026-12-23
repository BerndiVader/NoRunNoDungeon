using Godot;
using System;

public class Alert : CPUParticles2D
{
    public int chr;
    public float scale=1f;
    private ImageTexture texture;

    public override void _Ready()
    {
        texture=new ImageTexture();
        texture.CreateFromImage(ResourceUtils.fontTexture.GetRect(ResourceUtils.font.GetCharTxUvRect(chr)),1);
        Texture=texture;

        ScaleAmount=scale;
        Scale*=0.5f;
        OneShot=false;
        Emitting=true;
    }

    public override void _PhysicsProcess(float delta)
    {
        if(!Emitting)
        {
            SetPhysicsProcess(false);
            CallDeferred("queue_free");
        }
    }


}

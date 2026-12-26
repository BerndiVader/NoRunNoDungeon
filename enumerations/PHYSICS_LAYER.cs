using System;

[Flags]
public enum PHYSICS_LAYER : uint
{
    PLAYER       =1u<<0,
    LEVEL        =1u<<1,
    PLATFORM     =1u<<2,
    BONUS        =1u<<3,
    OBSTACLE     =1u<<4,
    ENEMIE       =1u<<5,
    BULLET       =1u<<6,
    WEAPON       =1u<<7,
    DESTROYABLES =1u<<8,
    COLLIDEABLE  =1u<<12,
}
using Godot;
using System;

public interface ILockable
{
    bool IsLocked {get;}
    bool TryLock();
    bool TryUnlock();
}

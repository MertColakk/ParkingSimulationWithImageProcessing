using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IFixedTickable
{
    void FixedTick(float fixedDeltaTime);
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class ActionItem : AbilityItem
{
    public virtual void Use(GameObject user)
    {
        Debug.Log("Using ability" + this);
    }
}

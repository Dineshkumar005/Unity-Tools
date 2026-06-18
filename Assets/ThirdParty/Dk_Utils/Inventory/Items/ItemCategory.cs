using System;
using UnityEngine;

[System.Serializable]
public class ItemCategory
{
    [SerializeField]
    private int id = Guid.NewGuid().GetHashCode();
    public string name = string.Empty;


    public int ID {  get { return id; } }

#if UNITY_EDITOR
    [SerializeField, HideInInspector]
    internal bool isDefault = false;
#endif

}

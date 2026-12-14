using UnityEngine;

public enum TeamType
{
    Player,
    Enemy
}

[RequireComponent(typeof(Health))]
public class Team : MonoBehaviour
{
    [SerializeField] private TeamType teamType;

    public TeamType Type => teamType;
}

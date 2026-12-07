using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(SortingGroup))]
public class YSort : MonoBehaviour
{
    [SerializeField] private int baseSortingOrder;
    [SerializeField, Min(1)] private int ordersPerWorldUnit = 100;

    private SortingGroup sortingGroup;

    private void Awake()
    {
        sortingGroup = GetComponent<SortingGroup>();
    }

    private void LateUpdate()
    {
        sortingGroup.sortingOrder =
            baseSortingOrder - Mathf.RoundToInt(transform.position.y * ordersPerWorldUnit);
    }
}

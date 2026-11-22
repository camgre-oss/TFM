using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Interaction
{
    public enum ItemKind
    {
        KeyItem,
        Bandage
    }

    [CreateAssetMenu(fileName = "Item_", menuName = "Our Liberty/Item")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string id = "item.";
        [SerializeField] private ItemKind kind;
        [SerializeField] private LocalizedText displayName;
        [SerializeField] private LocalizedText description;

        public string Id => id;
        public ItemKind Kind => kind;
        public LocalizedText DisplayName => displayName;
        public LocalizedText Description => description;
    }
}

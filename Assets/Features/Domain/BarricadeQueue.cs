using System;
using System.Collections.Generic;

namespace Survive.Domain
{
    // One entry per living enemy in spawn order. A slot reservation becomes an attack only on arrival.
    public sealed class BarricadeQueue
    {
        private readonly int _capacity;
        private readonly List<int> _slots = new List<int>();

        public BarricadeQueue(int slotCount)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException(nameof(slotCount));
            _capacity = slotCount;
        }

        public int SlotIndex(int enemyIndex) => _slots[enemyIndex];

        public int QueueIndex(int enemyIndex) => _slots[enemyIndex] < 0 ? enemyIndex - _capacity : -1;

        public void Add()
        {
            int slot = 0;
            while (slot < _capacity && _slots.Contains(slot))
                slot++;
            _slots.Add(slot < _capacity ? slot : -1);
        }

        public void RemoveAt(int enemyIndex)
        {
            int freed = _slots[enemyIndex];
            _slots.RemoveAt(enemyIndex);
            if (freed >= 0 && _slots.Count >= _capacity)
                _slots[_capacity - 1] = freed;
        }

        public void Clear() => _slots.Clear();
    }
}

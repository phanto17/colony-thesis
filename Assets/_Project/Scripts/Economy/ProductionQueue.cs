using System;
using System.Collections.Generic;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// The production queue of one factory (GDD section 9): the player's orders, oldest first,
    /// and the slots where items are made. On every tick with power, each slot in turn:
    /// <list type="number">
    /// <item>when idle, starts the next item of the first order, taking its inputs from storage;
    /// if they are missing it stays idle and later orders wait too (strict order);</item>
    /// <item>when working, moves one tick further;</item>
    /// <item>when the item is finished, puts all its outputs into storage if they all fit, and
    /// starts the next item at once; if they do not fit it waits and nothing is lost (decided
    /// 2026-12-03).</item>
    /// </list>
    /// Created by <see cref="ProductionSystem.CreateQueue"/>, ticked by <see cref="ProductionSystem"/>.
    /// </summary>
    public sealed class ProductionQueue
    {
        /// <summary>Fewest items one order may ask for.</summary>
        public const int MIN_ORDER_ITEMS = 1;

        /// <summary>Fewest ticks one item takes, however short its recipe.</summary>
        public const int MIN_ITEM_TICKS = 1;

        private readonly List<ProductionOrder> _orderList = new List<ProductionOrder>();
        private readonly ProductionSlot[] _slotArray;
        private readonly double _tickSeconds;

        internal ProductionQueue(int slotCount, double tickSeconds)
        {
            _slotArray = new ProductionSlot[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                _slotArray[i] = new ProductionSlot();
            }

            _tickSeconds = tickSeconds;
        }

        /// <summary>Orders not fully started yet, oldest first. The first one is worked on next.</summary>
        public IReadOnlyList<ProductionOrder> Orders => _orderList;

        /// <summary>The places where items are made at the same time.</summary>
        public IReadOnlyList<ProductionSlot> Slots => _slotArray;

        /// <summary>
        /// Whether on the last tick a slot was free and an order waiting, but storage did not
        /// hold the inputs of its next item.
        /// </summary>
        public bool IsWaitingForMaterials { get; private set; }

        /// <summary>
        /// Adds an order at the end of the queue. Nothing is taken from storage now; each item
        /// takes its inputs when it starts.
        /// </summary>
        public void AddOrder(RecipeDefinition recipe, int itemCount)
        {
            RequireValidRecipe(recipe, nameof(recipe));
            if (itemCount < MIN_ORDER_ITEMS)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(itemCount), itemCount, $"An order is for at least {MIN_ORDER_ITEMS} item.");
            }

            _orderList.Add(new ProductionOrder(recipe, itemCount));
        }

        /// <summary>
        /// Removes an order with the items it has not started. Items already in a slot finish.
        /// Nothing is given back, because items that have not started have taken nothing.
        /// </summary>
        public void CancelOrder(ProductionOrder order)
        {
            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            if (!_orderList.Remove(order))
            {
                throw new ArgumentException("The order is not in this queue.", nameof(order));
            }
        }

        /// <summary>Copies the orders and slots now, for a saved game.</summary>
        public ProductionQueueState CaptureState()
        {
            ProductionOrderState[] orderStateArray = new ProductionOrderState[_orderList.Count];
            for (int i = 0; i < _orderList.Count; i++)
            {
                orderStateArray[i] = new ProductionOrderState(_orderList[i].Recipe, _orderList[i].ItemsLeftToStart);
            }

            ProductionSlotState[] slotStateArray = new ProductionSlotState[_slotArray.Length];
            for (int i = 0; i < _slotArray.Length; i++)
            {
                slotStateArray[i] = _slotArray[i].CaptureState();
            }

            return new ProductionQueueState(orderStateArray, slotStateArray);
        }

        /// <summary>
        /// Replaces the orders and slots with a saved state. Checks the whole state first and
        /// changes nothing if it is invalid: a different number of slots, an order without a
        /// recipe or with fewer than one item, or a slot whose ticks do not make sense.
        /// </summary>
        public void Restore(ProductionQueueState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            RequireValidSavedOrders(state.Orders, nameof(state));
            RequireValidSavedSlots(state.Slots, nameof(state));

            _orderList.Clear();
            for (int i = 0; i < state.Orders.Count; i++)
            {
                ProductionOrderState order = state.Orders[i];
                _orderList.Add(new ProductionOrder(order.Recipe, order.ItemsLeftToStart));
            }

            for (int i = 0; i < _slotArray.Length; i++)
            {
                _slotArray[i].Restore(state.Slots[i]);
            }

            IsWaitingForMaterials = false;
        }

        // Called only while the colony has power; without power the whole queue pauses.
        // Allocates nothing.
        internal void Tick(GlobalStorage storage)
        {
            IsWaitingForMaterials = false;
            for (int i = 0; i < _slotArray.Length; i++)
            {
                TickSlot(_slotArray[i], storage);
            }
        }

        private static void RequireValidRecipe(RecipeDefinition recipe, string parameterName)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            bool isDurationValid = float.IsFinite(recipe.DurationSeconds) && recipe.DurationSeconds > 0f;
            if (!isDurationValid)
            {
                throw new ArgumentException(
                    $"'{recipe.name}' lasts {recipe.DurationSeconds} seconds; it must be a number above 0.",
                    parameterName);
            }
        }

        private static bool HasSpaceForAll(IReadOnlyList<ResourceAmount> outputs, GlobalStorage storage)
        {
            for (int i = 0; i < outputs.Count; i++)
            {
                if (storage.GetFreeSpace(outputs[i].Resource) < outputs[i].Amount)
                {
                    return false;
                }
            }

            return true;
        }

        // All outputs or none: a finished item never puts half of its outputs into storage.
        private static bool TryDeliver(ProductionSlot slot, GlobalStorage storage)
        {
            IReadOnlyList<ResourceAmount> outputs = slot.Recipe.Outputs;
            if (!HasSpaceForAll(outputs, storage))
            {
                return false;
            }

            for (int i = 0; i < outputs.Count; i++)
            {
                storage.Add(outputs[i].Resource, outputs[i].Amount);
            }

            slot.Clear();
            return true;
        }

        private void TickSlot(ProductionSlot slot, GlobalStorage storage)
        {
            if (slot.Status == ProductionSlotStatus.Idle)
            {
                TryStartNextItem(slot, storage);
            }

            if (slot.Status == ProductionSlotStatus.Working)
            {
                slot.Advance();
            }

            // A slot freed here starts its next item in the same tick, so no tick is lost
            // between items.
            if (slot.Status == ProductionSlotStatus.WaitingForSpace && TryDeliver(slot, storage))
            {
                TryStartNextItem(slot, storage);
            }
        }

        private void TryStartNextItem(ProductionSlot slot, GlobalStorage storage)
        {
            if (_orderList.Count == 0)
            {
                return;
            }

            ProductionOrder firstOrder = _orderList[0];
            if (!storage.TryRemove(firstOrder.Recipe.Inputs))
            {
                IsWaitingForMaterials = true;
                return;
            }

            slot.Start(firstOrder.Recipe, GetItemTicks(firstOrder.Recipe));
            firstOrder.TakeOneItem();
            if (firstOrder.ItemsLeftToStart == 0)
            {
                _orderList.RemoveAt(0);
            }
        }

        // The recipe's duration in whole ticks, rounded to the nearest tick: 10 s is 100 ticks
        // of 0.1 s. A very short recipe still takes one tick.
        private int GetItemTicks(RecipeDefinition recipe)
        {
            double ticks = Math.Round(recipe.DurationSeconds / _tickSeconds, MidpointRounding.AwayFromZero);
            return Math.Max(MIN_ITEM_TICKS, (int)ticks);
        }

        private static bool IsPossibleSlotState(ProductionSlotState slot)
        {
            if (slot.Recipe == null)
            {
                return slot.TicksDone == 0 && slot.TicksNeeded == 0;
            }

            return slot.TicksNeeded >= MIN_ITEM_TICKS && slot.TicksDone >= 0 && slot.TicksDone <= slot.TicksNeeded;
        }

        private static void RequireValidSavedOrders(IReadOnlyList<ProductionOrderState> orders, string parameterName)
        {
            for (int i = 0; i < orders.Count; i++)
            {
                ProductionOrderState order = orders[i];
                if (order.Recipe == null)
                {
                    throw new ArgumentException($"Saved order {i + 1} has no recipe.", parameterName);
                }

                RequireValidRecipe(order.Recipe, parameterName);
                if (order.ItemsLeftToStart < MIN_ORDER_ITEMS)
                {
                    throw new ArgumentException(
                        $"Saved order {i + 1} has {order.ItemsLeftToStart} items left; it must have at " +
                        $"least {MIN_ORDER_ITEMS}.",
                        parameterName);
                }
            }
        }

        private void RequireValidSavedSlots(IReadOnlyList<ProductionSlotState> slots, string parameterName)
        {
            if (slots.Count != _slotArray.Length)
            {
                throw new ArgumentException(
                    $"The saved queue has {slots.Count} slot(s); this factory has {_slotArray.Length}.", parameterName);
            }

            for (int i = 0; i < slots.Count; i++)
            {
                ProductionSlotState slot = slots[i];
                if (!IsPossibleSlotState(slot))
                {
                    throw new ArgumentException(
                        $"Saved slot {i + 1} has {slot.TicksDone} of {slot.TicksNeeded} ticks done, which " +
                        "is not possible.",
                        parameterName);
                }
            }
        }
    }
}

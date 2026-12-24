using System;

namespace Survive.Supplies
{
    public sealed class SupplyWallet
    {
        private readonly object _balanceLock = new object();
        private int _balance;

        public SupplyWallet(int initialBalance)
        {
            if (initialBalance < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialBalance));
            }

            _balance = initialBalance;
        }

        public int Balance
        {
            get
            {
                lock (_balanceLock)
                {
                    return _balance;
                }
            }
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            lock (_balanceLock)
            {
                if (amount > _balance)
                {
                    return false;
                }

                _balance -= amount;
                return true;
            }
        }

        public void Deposit(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            lock (_balanceLock)
            {
                _balance = checked(_balance + amount);
            }
        }
    }
}

#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot '../Assets/Features/Supplies/SupplyWallet.cs'
$walletSource = Get-Content -LiteralPath $sourcePath -Raw
$testSource = @'
namespace Survive.Supplies.Tests
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    public static class SupplyWalletTests
    {
        public static void Run()
        {
            DepositsAndSpendsUpdateTheBalance();
            InsufficientSpendingPreservesTheBalance();
            ZeroAmountsAreAccepted();
            NegativeAmountsAreRejected();
            DepositOverflowPreservesTheBalance();
            ConcurrentSpendsCannotOverdraw();
        }

        private static void DepositsAndSpendsUpdateTheBalance()
        {
            var wallet = new SupplyWallet(5);
            Assert(wallet.Balance == 5, "The wallet must report its opening balance.");
            wallet.Deposit(3);
            Assert(wallet.Balance == 8, "A deposit must add its amount to the balance.");
            Assert(wallet.TrySpend(2) && wallet.Balance == 6, "A spend must subtract its amount.");
            Assert(wallet.TrySpend(6) && wallet.Balance == 0, "The full balance can be spent.");
        }

        private static void InsufficientSpendingPreservesTheBalance()
        {
            var wallet = new SupplyWallet(5);
            Assert(!wallet.TrySpend(6) && wallet.Balance == 5,
                "A spend exceeding the balance must fail without deducting supplies.");
        }

        private static void ZeroAmountsAreAccepted()
        {
            var wallet = new SupplyWallet(0);
            wallet.Deposit(0);
            Assert(wallet.TrySpend(0) && wallet.Balance == 0,
                "Zero amounts must be accepted without affecting an empty wallet.");
        }

        private static void NegativeAmountsAreRejected()
        {
            var wallet = new SupplyWallet(5);
            AssertThrows<ArgumentOutOfRangeException>(() => new SupplyWallet(-1), "Negative opening balance");
            AssertThrows<ArgumentOutOfRangeException>(() => wallet.TrySpend(-1), "Negative spend");
            Assert(wallet.Balance == 5, "A rejected negative spend must preserve the balance.");
            AssertThrows<ArgumentOutOfRangeException>(() => wallet.Deposit(-1), "Negative deposit");
            Assert(wallet.Balance == 5, "A rejected negative deposit must preserve the balance.");
        }

        private static void DepositOverflowPreservesTheBalance()
        {
            var wallet = new SupplyWallet(int.MaxValue);
            AssertThrows<OverflowException>(() => wallet.Deposit(1), "Deposit beyond Int32.MaxValue");
            Assert(wallet.Balance == int.MaxValue, "An overflowing deposit must preserve the balance.");
        }

        private static void ConcurrentSpendsCannotOverdraw()
        {
            const int startingBalance = 5000;
            var wallet = new SupplyWallet(startingBalance);
            int successfulSpends = 0;
            Parallel.For(0, startingBalance * 2, _ =>
            {
                if (wallet.TrySpend(1))
                {
                    Interlocked.Increment(ref successfulSpends);
                }
            });

            Assert(successfulSpends == startingBalance && wallet.Balance == 0,
                "Concurrent callers must debit exactly the available balance.");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertThrows<TException>(Action operation, string description)
            where TException : Exception
        {
            try
            {
                operation();
            }
            catch (TException)
            {
                return;
            }

            throw new InvalidOperationException($"{description} must throw {typeof(TException).Name}.");
        }
    }
}
'@

Add-Type -TypeDefinition ($walletSource + [Environment]::NewLine + $testSource)
[Survive.Supplies.Tests.SupplyWalletTests]::Run()
Write-Output 'All six supply wallet regression tests passed.'

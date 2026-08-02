using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CoffeeShopManagementSystem.Adapter;
using CoffeeShopManagementSystem.Decorator;
using CoffeeShopManagementSystem.Facade;
using CoffeeShopManagementSystem.Factory;
using CoffeeShopManagementSystem.Models;
using CoffeeShopManagementSystem.Observer;
using CoffeeShopManagementSystem.Strategy;

namespace CoffeeShopManagementSystem
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// Implements IOrderObserver (Observer Pattern) to receive live status updates.
    /// </summary>
    public partial class MainWindow : Window, IOrderObserver
    {
        private readonly OrderFacade _orderFacade;

        public MainWindow()
        {
            InitializeComponent();

            // Initialize Facade
            _orderFacade = new OrderFacade();

            // Register MainWindow as an Observer (Observer Pattern)
            _orderFacade.RegisterObserver(this);

            // Initial UI updates
            UpdatePriceAndStock();
        }

        // ===================================================
        // OBSERVER PATTERN IMPLEMENTATION
        // ===================================================
        public void OnOrderStatusChanged(string status, string message)
        {
            // Update UI status labels when order status changes
            OrderStatusTitleText.Text = $"Status: {status}";
            OrderStatusDetailText.Text = message;

            // Change background tint based on status
            if (status.Contains("Failed"))
            {
                OrderStatusTitleText.Foreground = new SolidColorBrush(Colors.Red);
            }
            else if (status.Contains("Ready") || status.Contains("Completed"))
            {
                OrderStatusTitleText.Foreground = new SolidColorBrush(Colors.Green);
            }
            else
            {
                OrderStatusTitleText.Foreground = new SolidColorBrush(Color.FromRgb(211, 84, 0));
            }
        }

        // Event handler for drink selection changes
        private void OnDrinkSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePriceAndStock();
        }

        // Event handler for extra ingredient checkbox changes
        private void OnExtraChanged(object sender, RoutedEventArgs e)
        {
            UpdatePriceAndStock();
        }

        // Live calculation of price using Factory & Decorators
        private void UpdatePriceAndStock()
        {
            if (DrinkComboBox == null || StockStatusLabel == null || TotalPriceLabel == null)
            {
                return;
            }

            string drinkType = GetSelectedDrinkType();

            try
            {
                // 1. Factory Method to create base drink
                Drink currentDrink = DrinkFactory.CreateDrink(drinkType);

                // 2. Decorators for extras
                if (ExtraMilkCheckBox != null && ExtraMilkCheckBox.IsChecked == true)
                {
                    currentDrink = new MilkDecorator(currentDrink);
                }
                if (CaramelCheckBox != null && CaramelCheckBox.IsChecked == true)
                {
                    currentDrink = new FlavorDecorator(currentDrink, "Caramel Syrup", 0.75);
                }
                if (ChocolateCheckBox != null && ChocolateCheckBox.IsChecked == true)
                {
                    currentDrink = new FlavorDecorator(currentDrink, "Chocolate Syrup", 0.75);
                }
                if (ExtraShotCheckBox != null && ExtraShotCheckBox.IsChecked == true)
                {
                    currentDrink = new ExtraShotDecorator(currentDrink);
                }

                // Display live total price
                TotalPriceLabel.Content = $"${currentDrink.GetCost():F2}";

                // Update stock status display via Proxy/Facade
                int stock = _orderFacade.GetAvailableStock(drinkType);
                StockStatusLabel.Content = $"{stock} item(s) left";

                if (stock <= 0)
                {
                    StockStatusLabel.Foreground = new SolidColorBrush(Colors.Red);
                    StockStatusLabel.Content = "OUT OF STOCK";
                }
                else
                {
                    StockStatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error calculating price: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetSelectedDrinkType()
        {
            if (DrinkComboBox?.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content != null)
            {
                return selectedItem.Content.ToString() ?? "Coffee";
            }
            return "Coffee";
        }

        // Place Order button handler
        private void OnPlaceOrderClick(object sender, RoutedEventArgs e)
        {
            string drinkType = GetSelectedDrinkType();
            bool addMilk = ExtraMilkCheckBox.IsChecked == true;
            bool addCaramel = CaramelCheckBox.IsChecked == true;
            bool addChocolate = ChocolateCheckBox.IsChecked == true;
            bool addShot = ExtraShotCheckBox.IsChecked == true;

            // Determine payment strategy (Strategy & Adapter Patterns)
            IPaymentStrategy paymentStrategy = DeterminePaymentStrategy();

            // Execute order via Facade (Facade Pattern)
            bool success = _orderFacade.PlaceOrder(
                drinkType,
                addMilk,
                addCaramel,
                addChocolate,
                addShot,
                paymentStrategy,
                out string receipt);

            // Populate receipt in ListBox
            ReceiptListBox.Items.Clear();
            string[] receiptLines = receipt.Split('\n');
            foreach (string line in receiptLines)
            {
                ReceiptListBox.Items.Add(line);
            }

            // Update remaining stock UI
            UpdatePriceAndStock();
        }

        private IPaymentStrategy DeterminePaymentStrategy()
        {
            string selectedPayment = "Cash";
            if (PaymentComboBox?.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content != null)
            {
                selectedPayment = selectedItem.Content.ToString() ?? "Cash";
            }

            if (selectedPayment.StartsWith("Credit Card"))
            {
                // Adapter Pattern: Adapts External Payment Service to IPaymentStrategy
                return new CreditCardAdapter("Student Customer");
            }
            else if (selectedPayment.StartsWith("Digital Wallet"))
            {
                // Strategy Pattern: Digital Wallet Strategy
                return new DigitalWalletPaymentStrategy("Apple Pay");
            }
            else
            {
                // Strategy Pattern: Cash Strategy
                return new CashPaymentStrategy();
            }
        }
    }
}
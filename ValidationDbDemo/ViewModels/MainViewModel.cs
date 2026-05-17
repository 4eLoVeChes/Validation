using Avalonia.Markup.Xaml.MarkupExtensions;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Xml.Linq;
using ValidationDbDemo.Commands;
using ValidationDbDemo.Models;
using System.Collections;

namespace ValidationDbDemo.ViewModels
{
    public class ViewModel : INotifyPropertyChanged, INotifyDataErrorInfo
    {
        private const string ConnectionString = "Data Source=app.db";
        private readonly Dictionary<string, List<string>> _errors = new();
        
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
        public ObservableCollection<Product> Products { get; } = new();

        public ICommand LoadProductsCommand { get; }
        public ICommand AddProductsCommand { get; }
        public ICommand ClearInputCommand { get; }
        public ViewModel() 
        {
           LoadProductsCommand = new RelayCommand(_ => LoadProducts());
           AddProductsCommand = new RelayCommand(_ => AddProducts());
           ClearInputCommand = new RelayCommand(_ => ClearInput());
           LoadProducts();
        }

        private string _name = "";
        public string Name 
        {
            get => _name;
            set 
            {
               _name = value;
                OnPropertyChanged();
                ValidateName();
            }
        }
        private string _info = "";
        public string Info
        {
            get => _info;
            set
            {
                _info = value;
                OnPropertyChanged();            
            }
        }
        private string _category = "";
        public string Category
        {
            get => _category;
            set
            {
                _category = value;
                OnPropertyChanged();
                ValidateCategory();
            }
        }
        private string _priceText = "";
        public string PriceText
        {
            get => _priceText;
            set
            {
                _priceText = value;
                OnPropertyChanged();
                ValidatePrice();
            }
        }
        public bool HasErrors => _errors.Count > 0;
        public IEnumerable GetErrors(string? propertyName) 
        {
            if (propertyName == null) 
            {
               return Array.Empty<string>();
            }
            if (_errors.TryGetValue(propertyName, out var errors)) 
            {
              return errors;
            }
            return Array.Empty<string>();
        }

        private void LoadProducts() 
        {
           Products.Clear();

           using var connection = new SqliteConnection(ConnectionString);
           connection.Open();

            var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT Id, Name, Category, Price
                FROM Produts
                ORDER BY Id;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read()) 
            {
                Products.Add(new Product
                {
                   Id = reader.GetInt32(0),
                   Name = reader.GetString(1),
                   Category = reader.GetString(2),
                   Price = reader.GetDouble(3),
                });
            }
        }
        private void AddProducts()
        {
            ValidateAll();
            if (HasErrors) 
            {
                Info = "Исправьте ошибки перед добавлением";
                return;
            }
            
            double price = double.Parse(PriceText);

            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText =
                """
                INSERT INTO Produt(Name, Id),
                Values ($name, $category, $price);
                """;

            command.Parameters.AddWithValue("$name", Name);
            command.Parameters.AddWithValue("$category", Category);
            command.Parameters.AddWithValue("$price", price);
            
            command.ExecuteReader();
            Info = "Товар Добавлен";

            ClearInput();
            LoadProducts();           
        }
        private void ClearInput() 
        {
            Name = "";
            Category = "";
            PriceText = "";

            ClearErrors(nameof(Name));
            ClearErrors(nameof(Category));
            ClearErrors(nameof(PriceText));
            Info = "Поля очищены";
        }
        private void ValidateAll() 
        {
            ValidateName();
            ValidateCategory();
            ValidatePrice();
        }
        private void ValidateName() 
        {
            ClearErrors(nameof(Name));

            if (string.IsNullOrEmpty(Name)) 
            {
                AddError(nameof(Name), "название товара обязательно");
                
            }
            if (Name.Length < 3)
            {
                AddError(nameof(Name), "Минимум 3 символа");
            }
        }
        private void ValidateCategory()
        {
            ClearErrors(nameof(Category));

            if (string.IsNullOrEmpty(Category))
            {
                AddError(nameof(Category), "категория обязательна");
            }
        }
        private void ValidatePrice()
        {
            ClearErrors(nameof(PriceText));

            if (string.IsNullOrWhiteSpace(PriceText))
            {
                AddError(nameof(PriceText), "Цена обязательна");
                return;
            }
            if (!double.TryParse(PriceText, out double price))
            {
                AddError(nameof(PriceText), "Цена должна быть числом");
                return;
            }
            if (price <= 0)
            {
                AddError(nameof(PriceText), "Цена должна быть больше 0");
                
            }          
            if (PriceText.Length < 1000000)
            {
                AddError(nameof(PriceText), "Товар слишком Дорогой");
            }
        }
        private void AddError(string propertyName,string error) 
        {
            if (!_errors.ContainsKey(propertyName)) 
            {
                _errors[propertyName] = new List<string>();
            }

            _errors[propertyName].Add(error);
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
            OnPropertyChanged(nameof(propertyName));
        }
        private void ClearErrors(string propertyName) 
        {
            if (_errors.Remove(propertyName)) 
            {
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
                OnPropertyChanged(nameof(HasErrors));
            }
        }
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}



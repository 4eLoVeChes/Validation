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
using ValidationDbDemo.Data;
using Microsoft.EntityFrameworkCore;

namespace ValidationDbDemo.ViewModels
{
    public class ViewModel : INotifyPropertyChanged, INotifyDataErrorInfo
    {       
        private readonly Dictionary<string, List<string>> _errors = new();
        
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
        public ObservableCollection<Product> Products { get; } = new();

        public ICommand LoadProductsCommand { get; }

        public ICommand UpdateProductsCommand { get; }
        public ICommand DeleteProductsCommand { get; }
        public ICommand AddProductsCommand { get; }
        public ICommand ClearInputCommand { get; }
        public ViewModel() 
        {
           LoadProductsCommand = new AsyncRelayCommand(LoadProductsAsync);
            UpdateProductsCommand = new AsyncRelayCommand(UpdateProductAsync);
            DeleteProductsCommand = new AsyncRelayCommand(DeleteProductAsync);
            AddProductsCommand = new AsyncRelayCommand(AddProductsAsync);
           ClearInputCommand = new AsyncRelayCommand(ClearInputAsync);

            _ = InitializeAsync();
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
        private Product? _selectedProduct;
        public Product? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                _selectedProduct = value;
                OnPropertyChanged();
                if (value != null) 
                {
                   Name = value.Name;
                   Category = value.Category;
                   PriceText = value.Price.ToString();
                }
            }
        }
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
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
        private async Task InitializeAsync() 
        {
            await CreateDataBaseAsync();
            await LoadProductsAsync();
        }
        private async Task CreateDataBaseAsync() 
        {
            using var db = new AppDbContext();
            await db.Database.EnsureCreatedAsync();
            bool hasProduct = await db.Products.AnyAsync();
            if (!hasProduct) 
            {
                db.Products.AddRange(
                   new Product { Name = "Ноутбук", Category = "Компьютеры и ноутбуки", Price = 85000},
                   new Product { Name = "Мышь", Category = "Перефирия", Price = 3000 },
                   new Product { Name = "Клавиатура", Category = "Перефирия", Price = 5000 }
                );
                await db.SaveChangesAsync();
            }
        }

        private async Task LoadProductsAsync() 
        {
            IsLoading = true;
            Info = "Загрузка...";

           Products.Clear();

            await Task.Delay(500);

            using var db = new AppDbContext();
            var products = await db.Products
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .ToListAsync();
            foreach (var product in products) 
            {
               Products.Add( product );
            }

            Info = $"Загруженно товаров {Products.Count}";
            IsLoading = false;
        }
        private async Task AddProductsAsync()
        {
            ValidateAll();
            if (HasErrors) 
            {
                Info = "Исправьте ошибки перед добавлением";
                return;
            }
            
            double price = double.Parse(PriceText);
            IsLoading = true ;
            Info = "Добавление...";

            using var db = new AppDbContext();
            var products = new Product
            {
                Name = Name,
                Category = Category,
                Price = price
            };
            db.Products.Add( products );
            await db.SaveChangesAsync();

            await ClearInputAsync();
            await LoadProductsAsync();
            Info = "Товар добавлен";
            IsLoading = false;
        }
        private async Task UpdateProductAsync()
        {
           
            if (SelectedProduct == null)
            {
                Info = "Выберите товар для изменения";
                return;
            }
            ValidateAll();
            if (HasErrors)
            {
                Info = "Исправьте ошибки перед добавлением";
                return;
            }

                double price = double.Parse(PriceText);
                IsLoading = true;
                Info = "Обновление...";

                using var db = new AppDbContext();
                var products = await db.Products.FirstOrDefaultAsync(p => p.Id == SelectedProduct.Id);
                if (products == null)
                {
                    Info = "Товар не найден";
                    IsLoading = false;
                    return;
                }
                products.Name = Name;
                products.Category = Category;
                products.Price = price;
                await db.SaveChangesAsync();

                await ClearInputAsync();
                await LoadProductsAsync();
                Info = "Товар добавлен";
                IsLoading = false;
            
        }
        private async Task DeleteProductAsync()
        {

            if (SelectedProduct == null)
            {
                Info = "Выберите товар для удаления";
                return;
            }
            ValidateAll();
           

            double price = double.Parse(PriceText);
            IsLoading = true;
            Info = "Стирание с лица земли...";

            using var db = new AppDbContext();
            var products = await db.Products.FirstOrDefaultAsync(p => p.Id == SelectedProduct.Id);
            if (products == null)
            {
                Info = "Товар не найден";
                IsLoading = false;
                return;
            }
            db.Products.Remove(products);
            await db.SaveChangesAsync();

            await ClearInputAsync();
            await LoadProductsAsync();
            Info = "товар удален добавлен";
            IsLoading = false;

        }
        private  Task ClearInputAsync() 
        {
            Name = "";
            Category = "";
            PriceText = "";
            SelectedProduct = null;

            ClearErrors(nameof(Name));
            ClearErrors(nameof(Category));
            ClearErrors(nameof(PriceText));
            Info = "Поля очищены";
            return Task.CompletedTask;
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
            if (PriceText.Length > 1000000)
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



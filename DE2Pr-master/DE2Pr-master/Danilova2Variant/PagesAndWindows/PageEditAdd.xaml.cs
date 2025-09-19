using DE2Pr.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace DE2Pr.PagesAndWindows
{
    public partial class PageEditAdd : Window
    {
        private Product currentProduct;

        public PageEditAdd(Product product = null)
        {
            InitializeComponent();
            this.DataContext = this;

            if (product != null)
            {
                currentProduct = product;
                FillPartnerData(product);
            }
            else
            {
                LoadPartnerTypes();
            }
        }

        private void LoadPartnerTypes(int? selectedProductTypeId = null)
        {
            using (var db = new de_2prEntities())
            {
                var productTypes = db.ProductTypes.ToList();
                ProductTypeComboBox.ItemsSource = productTypes;
                ProductTypeComboBox.DisplayMemberPath = "ProductType";
                ProductTypeComboBox.SelectedValuePath = "IDProductType";
            }
            this.Dispatcher.InvokeAsync(() =>
            {
                if (selectedProductTypeId.HasValue &&
                    ProductTypeComboBox.Items.Cast<ProductTypes>().Any(pt => pt.IDProductType == selectedProductTypeId))
                {
                    ProductTypeComboBox.SelectedValue = selectedProductTypeId.Value;
                }
                else if (ProductTypeComboBox.Items.Count > 0)
                {
                    ProductTypeComboBox.SelectedIndex = 0;
                }
            }, System.Windows.Threading.DispatcherPriority.Background);
        }
        private void FillPartnerData(Product product)
        {
            ProductNameTextBox.Text = product.ProductName;

            ArticleTextBox.Text = product.Article.ToString();
            RollWidthTextBox.Text = product.RollWidthInMeters.ToString();
            MinCostTextBox.Text = product.MinimumCostForAPartner.ToString();

            LoadPartnerTypes(product.IDTypeProduct);
        }
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ProductNameTextBox.Text) ||
                    string.IsNullOrWhiteSpace(ArticleTextBox.Text) ||
                    string.IsNullOrWhiteSpace(RollWidthTextBox.Text) ||
                    string.IsNullOrWhiteSpace(MinCostTextBox.Text) ||
                    ProductTypeComboBox.SelectedValue == null)
                {
                    MessageBox.Show("Пожалуйста, заполните все поля.");
                    return;
                }

                var productName = ProductNameTextBox.Text;

                if (!int.TryParse(ArticleTextBox.Text, out int article))
                {
                    MessageBox.Show("Артикул должен быть целым числом.");
                    return;
                }

                if (!double.TryParse(RollWidthTextBox.Text, out double rollWidth))
                {
                    MessageBox.Show("Ширина рулона введена некорректно.");
                    return;
                }
                if (rollWidth < 0)
                {
                    MessageBox.Show("Ширина рулона не может быть отрицательной.");
                    return;
                }
                rollWidth = Math.Round(rollWidth, 2);

                if (!decimal.TryParse(MinCostTextBox.Text, out decimal minCost))
                {
                    MessageBox.Show("Минимальная стоимость введена некорректно.");
                    return;
                }
                if (minCost < 0)
                {
                    MessageBox.Show("Минимальная стоимость не может быть отрицательной.");
                    return;
                }
                minCost = Math.Round(minCost, 2);

                var selectedProductTypeId = (int)ProductTypeComboBox.SelectedValue;

                using (var db = new de_2prEntities())
                {
                    var exists = db.ProductTypes.Any(pt => pt.IDProductType == selectedProductTypeId);
                    if (!exists)
                    {
                        MessageBox.Show("Выбранный тип партнёра не существует в базе данных.");
                        return;
                    }

                    if (currentProduct == null)
                    {
                        var newProduct = new Product
                        {
                            ProductName = productName,
                            Article = article.ToString(),
                            RollWidthInMeters = rollWidth,
                            MinimumCostForAPartner = (int?)Math.Round(minCost),

                            IDTypeProduct = selectedProductTypeId
                        };
                        db.Product.Add(newProduct);
                    }
                    else
                    {
                        currentProduct = db.Product.Find(currentProduct.IDProduct);
                        if (currentProduct != null)
                        {
                            currentProduct.Article = article.ToString();
                            currentProduct.ProductName = productName;
                            currentProduct.RollWidthInMeters = rollWidth;
                            currentProduct.MinimumCostForAPartner = (int)Math.Round(minCost);
                            currentProduct.IDTypeProduct = selectedProductTypeId;

                            db.Entry(currentProduct).State = EntityState.Modified;
                        }
                    }
                    db.SaveChanges();
                    MessageBox.Show("Данные успешно сохранены!");
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении данных: {ex.Message}");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
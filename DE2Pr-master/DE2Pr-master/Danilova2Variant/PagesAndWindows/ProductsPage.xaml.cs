using DE2Pr.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace DE2Pr.PagesAndWindows
{
    /// <summary>
    /// Логика взаимодействия для ProductsPage.xaml
    /// </summary>
    public partial class ProductsPage : Page
    {
        ObservableCollection<Product> products { get; set; } = new ObservableCollection<Product>();
        public ProductsPage()
        {
            InitializeComponent();
            Load();
        }
        public void Load()
        {
            try
            {
                using (var db = new de_2prEntities())
                {
                    var productData = db.Product
                        .Include("ProductTypes")
                        .Include("ProductMaterial.Material.TypeMaterials")
                        .ToList();

                    products = new ObservableCollection<Product>();

                    products = new ObservableCollection<Product>(
                        productData.Select(product =>
                        {
                            decimal sum = product.ProductMaterial.Sum(pm =>
                            {
                                decimal required = (decimal)(pm.RequiredAmountOfMaterial ?? 0);
                                decimal unit = (decimal)(pm.Material?.UnitPrice ?? 0);
                                decimal defect = (decimal)(pm.Material?.TypeMaterials?.PercentageOfMaterialDefects ?? 0);
                                return required * unit * (1 + defect / 100m);
                            });

                            decimal coef = (decimal)(product.ProductTypes?.ProductTypeCoefficient ?? 1);
                            decimal calculated = Math.Max(0, Math.Round(sum * coef, 2));

                            return new Product
                            {
                                IDProduct = product.IDProduct,
                                ProductName = product.ProductName,
                                ProductTypes = product.ProductTypes,
                                Article = product.Article,
                                MinimumCostForAPartner = product.MinimumCostForAPartner,
                                IDTypeProduct = product.IDTypeProduct,
                                RollWidthInMeters = product.RollWidthInMeters,
                                CalculatedCost = calculated
                            };
                        })
                    );

                    DGProduct.ItemsSource = products;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }
        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            PageEditAdd addPage = new PageEditAdd();
            addPage.ShowDialog();
            Load();
        }

        private void btnMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (DGProduct.SelectedItem is Product selectedProduct)
            {
                var materialsPage = new MaterialsForProductPage(selectedProduct.IDProduct);
                NavigationService.Navigate(materialsPage);

            }
            else
            {
                MessageBox.Show("Выберите партнера для расчета.");
            }
        }

        private void DGProduct_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (DGProduct.SelectedItem is Product selectedProduct)
            {
                PageEditAdd editPage = new PageEditAdd(selectedProduct);
                editPage.ShowDialog();
                Load();
            }
        }
    }
}

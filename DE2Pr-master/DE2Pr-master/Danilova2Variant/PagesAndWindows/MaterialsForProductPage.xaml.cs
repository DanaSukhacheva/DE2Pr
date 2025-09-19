using DE2Pr.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DE2Pr.PagesAndWindows
{
    public partial class MaterialsForProductPage : Page
    {
        private int productId;
        private List<MaterialInfo> materials = new List<MaterialInfo>();
        private double productTypeCoefficient;
        private int productTypeId;
        private double rollWidthInMeters;
        private double minCostForPartner;
        public MaterialsForProductPage(int productId)
        {
            InitializeComponent();
            this.productId = productId;
            LoadMaterialsForProduct();
        }
        private void LoadMaterialsForProduct()
        {
            try
            {
                using (var db = new de_2prEntities())
                {
                    var product = db.Product
                        .Include("ProductTypes")
                        .Include("ProductMaterial.Material.TypeMaterials")
                        .FirstOrDefault(p => p.IDProduct == productId);

                    if (product == null)
                    {
                        MessageBox.Show("Продукт не найден.");
                        return;
                    }

                    ProductNameTextBlock.Text = $"Продукт: {product.ProductName}";

                    productTypeId = product.IDTypeProduct ?? -1;
                    rollWidthInMeters = product.RollWidthInMeters ?? 0;
                    minCostForPartner = product.MinimumCostForAPartner ?? 0;
                    productTypeCoefficient = product.ProductTypes?.ProductTypeCoefficient ?? 1.0;

                    materials = product.ProductMaterial
                        .Select(pm => new MaterialInfo
                        {
                            IDMaterial = pm.Material.IDMaterial,
                            IDMaterialType = pm.Material.IDMaterialType,
                            NameMaterial = pm.Material.NameMaterial,
                            RequiredAmountOfMaterial = pm.RequiredAmountOfMaterial ?? 0,
                            QuantityInStock = pm.Material.QuantityInStock,
                            PercentageOfMaterialDefects = pm.Material.TypeMaterials?.PercentageOfMaterialDefects ?? 0
                        })
                        .ToList();

                    MaterialsDataGrid.ItemsSource = materials;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message);
            }
        }
        private void CalculatePurchase_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(QuantityProducedTextBox.Text, out int quantityProduced) || quantityProduced <= 0)
            {
                MessageBox.Show("Введите корректное количество продукции (целое положительное число).");
                return;
            }

            var results = new List<string>();

            foreach (var mat in materials)
            {
                int needed = CalculateRequiredMaterialQuantity(
                    productTypeId,
                    rollWidthInMeters,
                    minCostForPartner,
                    mat.IDMaterialType,
                    quantityProduced,
                    mat.QuantityInStock,
                    mat.PercentageOfMaterialDefects,
                    productTypeCoefficient);

                if (needed == -1)
                    results.Add($"Материал '{mat.NameMaterial}': Ошибка данных.");
                else
                    results.Add($"Материал '{mat.NameMaterial}': Нужно закупить {needed} ед.");
            }

            ResultTextBlock.Text = string.Join(Environment.NewLine, results);
        }

        private int CalculateRequiredMaterialQuantity(
            int productTypeId,
            double param1,
            double param2,
            int materialTypeId,
            double quantityProduced,
            double quantityInStock,
            double defectPercent,
            double productTypeCoefficient)
        {
            if (productTypeId <= 0 || materialTypeId <= 0 || quantityProduced <= 0 || param1 <= 0 || param2 <= 0 || quantityInStock < 0)
            {
                return -1;
            }
            double materialPerUnit = param1 * param2 * productTypeCoefficient;
            double materialPerUnitWithDefects = materialPerUnit * (1 + defectPercent / 100.0);
            double totalMaterialRequired = materialPerUnitWithDefects * quantityProduced;
            double quantityToPurchase = totalMaterialRequired - quantityInStock;

            if (quantityToPurchase <= 0)
                return 0;

            return (int)Math.Ceiling(quantityToPurchase);
        }

        private class MaterialInfo
        {
            public int IDMaterial { get; set; }
            public int IDMaterialType { get; set; }
            public string NameMaterial { get; set; }
            public double RequiredAmountOfMaterial { get; set; }
            public int QuantityInStock { get; set; }
            public double PercentageOfMaterialDefects { get; set; }
        }

        private void QuantityProducedTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            
        }
    }
}

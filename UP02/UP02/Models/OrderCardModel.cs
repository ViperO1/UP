using System;
using System.Collections.Generic;
using System.Text;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UP02.Models
{
    public class OrderCardModel
    {
        public Order SourceOrder { get; }

        public OrderCardModel(Order order)
        {
            SourceOrder = order;
        }

        public int Id => SourceOrder.Id;

        public string OrderArticle
        {
            get
            {
                if (SourceOrder.OrderItems == null || !SourceOrder.OrderItems.Any())
                {
                    return $"Заказ №{SourceOrder.Id} (код: {SourceOrder.PickupCode})";
                }

                IEnumerable<string> itemsList = SourceOrder.OrderItems
                    .Select(oi => $"{oi.Product?.Article ?? "—"} ({oi.Amount} шт.)");
                string articlesText = string.Join(", ", itemsList);
                return articlesText;
            }
        }

        public string StatusName => SourceOrder.Status?.Name ?? "Не указан";

        public string PickupAddress
        {
            get
            {
                PickupPoint? point = SourceOrder.PickupPoint;
                if (point == null)
                {
                    return "Адрес не указан";
                }

                List<string> parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(point.PostalCode))
                {
                    parts.Add(point.PostalCode);
                }

                if (point.City != null)
                {
                    parts.Add($"г. {point.City.Name}");
                }

                if (point.Street != null)
                {
                    parts.Add($"ул. {point.Street.Name}");
                }

                if (point.Building != null)
                {
                    parts.Add($"д. {point.Building.Number}");
                }

                return string.Join(", ", parts);
            }
        }

        public string OrderDateText => SourceOrder.OrderDate.ToString("dd.MM.yyyy");
        public string DeliveryDateText => SourceOrder.DeliveryDate.ToString("dd.MM.yyyy");
    }
}


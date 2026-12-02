using System.ComponentModel.DataAnnotations;
using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public class CheckoutViewModel
{
    [Display(Name = "Страна"), Required, StringLength(100)]
    public string Country { get; set; } = "Казахстан";

    [Display(Name = "Город"), Required, StringLength(100)]
    public string City { get; set; } = "";

    [Display(Name = "Улица"), Required, StringLength(100)]
    public string Street { get; set; } = "";

    [Display(Name = "Дом"), Required, StringLength(100)]
    public string House { get; set; } = "";

    [Display(Name = "Квартира"), StringLength(100)]
    public string? Apartment { get; set; }

    [Display(Name = "Почтовый индекс"), Required, StringLength(100)]
    public string PostalCode { get; set; } = "";

    [Display(Name = "Комментарий"), StringLength(1000)]
    public string? Comment { get; set; }

    [Display(Name = "Способ оплаты"), Required]
    public string PaymentMethod { get; set; } = OrderOptions.Demo;

    [Display(Name = "Способ доставки"), Required]
    public string DeliveryMethod { get; set; } = OrderOptions.Courier;
}

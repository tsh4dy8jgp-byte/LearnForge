using Microsoft.EntityFrameworkCore;

public static class Invoices
{
    /// <summary>Saves an open order for the customer with this email. The customer is created when there is none.</summary>
    public static void PlaceOrder(Shop shop, string email, int cents)
    {
        // lab:begin Step 8: green with the in-memory provider, refused by a real database.
        // lab:give var id = shop.Customers.Where(c => c.Email == email).Select(c => c.Id).SingleOrDefault();
        // lab:give shop.Orders.Add(new Order { CustomerId = id, Cents = cents });
        // lab:give shop.SaveChanges();
        var customer = shop.Customers.SingleOrDefault(c => c.Email == email);
        if (customer is null) shop.Customers.Add(customer = new Customer { Name = email.Split('@')[0], Email = email });
        customer.Orders.Add(new Order { Cents = cents });
        shop.SaveChanges();
        // lab:end
    }
}

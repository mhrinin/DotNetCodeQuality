# DCQ0002: duplicate code

DCQ0002 reports blocks of code that are repeated within one project. It is off by default; turn it on with `<DotNetCodeQualityDuplication>true</DotNetCodeQualityDuplication>`. It never runs in test projects.

## How a match is found

- Each file is read as a list of tokens. Identifiers match only by exact name. Keywords, operators and punctuation match by kind. Literals also match by kind only, so `"a"` matches `"b"` and `1` matches `2`.
- Whitespace, line breaks and comments are ignored. `using` directives and generated code are skipped.
- A run of at least 100 identical tokens (`DotNetCodeQualityMinDuplicateTokens`) is reported if the copy spans at least 10 lines. The 10-line minimum is fixed.
- Files are ordered by path. The first occurrence is the original and every later one gets the warning, so the original is the file whose path sorts first, not the one written first.
- Only the files of one project are compared. For copies across projects, see [Duplicate code across projects](../README.md#duplicate-code-across-projects).

## Examples

Every example was built with the analyzer at its default settings, and each warning below is the build's output. Line numbers in the warnings refer to the full sample files, which start with a `namespace` line.

| # | Change | Result |
| --- | --- | --- |
| 1 | [Method copied into another file](#1-method-copied-into-another-file) | Reported |
| 2 | [Copy with different string and number literals](#2-copy-with-different-string-and-number-literals) | Reported |
| 3 | [Copy reformatted, with comments added](#3-copy-reformatted-with-comments-added) | Reported |
| 4 | [Copy with renamed variables](#4-copy-with-renamed-variables) | Not reported |
| 5 | [Copy with one line changed in the middle](#5-copy-with-one-line-changed-in-the-middle) | Reported twice |
| 6 | [Short helper copied](#6-short-helper-copied) | Not reported |
| 7 | [Long query on fewer than 10 lines](#7-long-query-on-fewer-than-10-lines) | Not reported |
| 8 | [The same query, one call per line](#8-the-same-query-one-call-per-line) | Reported |
| 9 | [Copy inside the same file](#9-copy-inside-the-same-file) | Reported |
| 10 | [Three copies of one helper](#10-three-copies-of-one-helper) | Reported twice |
| 11 | [DTO and entity with the same properties](#11-dto-and-entity-with-the-same-properties) | Reported |
| 12 | [Copy in generated code](#12-copy-in-generated-code) | Not reported |
| 13 | [One method pasted together from two others](#13-one-method-pasted-together-from-two-others) | Reported twice |

### 1. Method copied into another file

`Orders/OrderService.cs`:

```csharp
public sealed class OrderService
{
    public decimal CalculateTotal(Order order)
    {
        if (order.Lines.Count == 0)
        {
            return 0m;
        }

        var subtotal = 0m;
        foreach (var line in order.Lines)
        {
            var price = line.UnitPrice * line.Quantity;
            if (line.Quantity >= 10)
            {
                price -= price * 0.05m;
            }

            subtotal += price;
        }

        if (order.Customer.IsPremium)
        {
            subtotal -= subtotal * 0.1m;
        }

        var tax = subtotal * order.Customer.Region.TaxRate;
        var shipping = subtotal >= 100m ? 0m : order.ShippingCost;
        return decimal.Round(subtotal + tax + shipping, 2);
    }
}
```

`Billing/InvoiceService.cs` has another method, then the same method under the name `CalculateInvoiceAmount`:

```csharp
public sealed class InvoiceService
{
    public string InvoiceNumber(Order order) => $"INV-{order.PlacedAt:yyyyMM}-{order.Id:D6}";

    public decimal CalculateInvoiceAmount(Order order)
    {
        if (order.Lines.Count == 0)
        {
            return 0m;
        }

        ...
    }
}
```

```text
Orders/OrderService.cs(5,34): warning DCQ0002: 29 lines duplicated from Billing/InvoiceService.cs:7; move the shared code to one place
```

The match starts after the method name, at the first token the two files share. The warning lands on `OrderService` even if it was written first: `Billing/` sorts before `Orders/`, so `InvoiceService` counts as the original.

### 2. Copy with different string and number literals

`Customers/RegistrationValidator.cs`:

```csharp
public sealed class RegistrationValidator
{
    public IReadOnlyList<string> Validate(Customer customer)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            errors.Add("Name is required.");
        }
        else if (customer.Name.Length > 100)
        {
            errors.Add("Name must be at most 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            errors.Add("Email is required.");
        }
        else if (!customer.Email.Contains('@'))
        {
            errors.Add("Email must contain '@'.");
        }

        if (customer.Phone.Length > 20)
        {
            errors.Add("Phone must be at most 20 characters.");
        }

        return errors;
    }
}
```

`Customers/ProfileValidator.cs` is a copy with every message, every limit and the `'@'` character changed:

```diff
-public sealed class RegistrationValidator
+public sealed class ProfileValidator
-            errors.Add("Name is required.");
+            errors.Add("Please enter your full name.");
-        else if (customer.Name.Length > 100)
+        else if (customer.Name.Length > 80)
-            errors.Add("Name must be at most 100 characters.");
+            errors.Add("Your name is too long (80 characters max).");
-            errors.Add("Email is required.");
+            errors.Add("Please enter an email address.");
-        else if (!customer.Email.Contains('@'))
+        else if (!customer.Email.Contains('.'))
-            errors.Add("Email must contain '@'.");
+            errors.Add("This does not look like an email address.");
-        if (customer.Phone.Length > 20)
+        if (customer.Phone.Length > 15)
-            errors.Add("Phone must be at most 20 characters.");
+            errors.Add("Phone numbers have at most 15 digits.");
```

```text
Customers/RegistrationValidator.cs(4,1): warning DCQ0002: 30 lines duplicated from Customers/ProfileValidator.cs:4; move the shared code to one place
```

Literals are compared by kind only. The class names differ, so the match starts at the class's opening brace.

### 3. Copy reformatted, with comments added

`Reporting/RevenueReport.cs` copies `CalculateTotal` from example 1, with braces moved, short blocks joined onto one line, the conditional split over three lines and comments added:

```csharp
/// <summary>Revenue figures for the monthly report.</summary>
public sealed class RevenueReport
{
    // Copied from OrderService so the report does not depend on it.
    public decimal OrderRevenue(Order order) {
        if (order.Lines.Count == 0) { return 0m; }

        var subtotal = 0m;
        foreach (var line in order.Lines) {
            var price = line.UnitPrice * line.Quantity;

            // bulk discount
            if (line.Quantity >= 10) { price -= price * 0.05m; }

            subtotal += price;
        }

        if (order.Customer.IsPremium) { subtotal -= subtotal * 0.1m; } // loyalty discount

        var tax = subtotal * order.Customer.Region.TaxRate;
        var shipping = subtotal >= 100m
            ? 0m
            : order.ShippingCost;
        return decimal.Round(subtotal + tax + shipping, 2);
    }
}
```

```text
Reporting/RevenueReport.cs(7,32): warning DCQ0002: 22 lines duplicated from Orders/OrderService.cs:5; move the shared code to one place
```

Layout and comments are not tokens. The line count is the copy's, not the original's.

### 4. Copy with renamed variables

`Quotes/QuoteService.cs` copies `CalculateTotal` from example 1, renaming `order`, `subtotal`, `line` and `price`:

```csharp
public sealed class QuoteService
{
    public decimal Estimate(Order quote)
    {
        if (quote.Lines.Count == 0)
        {
            return 0m;
        }

        var sum = 0m;
        foreach (var item in quote.Lines)
        {
            var amount = item.UnitPrice * item.Quantity;
            if (item.Quantity >= 10)
            {
                amount -= amount * 0.05m;
            }

            sum += amount;
        }

        if (quote.Customer.IsPremium)
        {
            sum -= sum * 0.1m;
        }

        var tax = sum * quote.Customer.Region.TaxRate;
        var shipping = sum >= 100m ? 0m : quote.ShippingCost;
        return decimal.Round(sum + tax + shipping, 2);
    }
}
```

No warning. Identifiers match only by exact name, and the renamed variables appear on almost every line, so no unchanged run comes close to 100 tokens.

### 5. Copy with one line changed in the middle

`Orders/OrderSummary.cs`:

```csharp
public sealed class OrderSummary
{
    public string Build(Order order)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Order #{order.Id}");
        builder.AppendLine($"Placed: {order.PlacedAt:yyyy-MM-dd}");
        builder.AppendLine($"Customer: {order.Customer.Name} <{order.Customer.Email}>");
        builder.AppendLine($"Phone: {order.Customer.Phone}");
        builder.AppendLine($"Region: {order.Customer.Region.Name}");
        builder.AppendLine();
        foreach (var line in order.Lines)
        {
            var amount = line.UnitPrice * line.Quantity;
            builder.AppendLine($"{line.Sku,-12} {line.Description,-30} {line.Quantity,5} x {line.UnitPrice,10:C} = {amount,12:C}");
        }

        builder.AppendLine();
        var subtotal = order.Lines.Sum(line => line.UnitPrice * line.Quantity);
        builder.AppendLine($"Subtotal: {subtotal,12:C}");
        var tax = subtotal * order.Customer.Region.TaxRate;
        builder.AppendLine($"Tax: {tax,12:C}");
        builder.AppendLine($"Shipping: {order.ShippingCost,12:C}");
        builder.AppendLine($"Total: {subtotal + tax + order.ShippingCost,12:C}");
        if (order.Customer.IsPremium)
        {
            builder.AppendLine("Premium customer: free returns within 60 days.");
        }

        return builder.ToString();
    }
}
```

`Shipping/PackingSlip.cs` is a copy that changes the empty line printed after the loop:

```diff
-public sealed class OrderSummary
+public sealed class PackingSlip
-    public string Build(Order order)
+    public string Print(Order order)
         ...
         }

-        builder.AppendLine();
+        builder.AppendLine(new string('-', 60));
         var subtotal = order.Lines.Sum(line => line.UnitPrice * line.Quantity);
```

```text
Shipping/PackingSlip.cs(7,24): warning DCQ0002: 16 lines duplicated from Orders/OrderSummary.cs:7; move the shared code to one place
Shipping/PackingSlip.cs(22,47): warning DCQ0002: 15 lines duplicated from Orders/OrderSummary.cs:22; move the shared code to one place
```

The edit splits the match in two. Each half is still 100 tokens over 10 lines, so each is reported.

### 6. Short helper copied

The same helper in `Customers/CustomerImport.cs` and `Newsletter/SubscriberList.cs`:

```csharp
public static string NormalizeEmail(string email)
{
    if (string.IsNullOrWhiteSpace(email))
    {
        return string.Empty;
    }

    var trimmed = email.Trim();
    var at = trimmed.IndexOf('@');
    if (at <= 0 || at == trimmed.Length - 1)
    {
        return string.Empty;
    }

    return trimmed.ToLowerInvariant();
}
```

No warning. The block spans enough lines but has about 75 tokens. With `DotNetCodeQualityMinDuplicateTokens` set to 75 it is reported; at 80 it is not.

### 7. Long query on fewer than 10 lines

The same member in `Marketing/CampaignTargets.cs` and `Reporting/SalesReport.cs`:

```csharp
public IReadOnlyList<string> TopCustomers(IEnumerable<Order> orders) =>
    orders.Where(order => order.Lines.Count > 0 && !order.Customer.IsPremium).GroupBy(order => order.Customer.Email)
        .Select(group => new { Email = group.Key, Total = group.Sum(order => order.Lines.Sum(line => line.UnitPrice * line.Quantity)), Count = group.Count() })
        .Where(customer => customer.Total > 1000m && customer.Count >= 3).OrderByDescending(customer => customer.Total).ThenBy(customer => customer.Email)
        .Take(10).Select(customer => $"{customer.Email}: {customer.Total:C} in {customer.Count} orders").ToList();
```

No warning. The duplicated block has about 170 tokens but spans only 7 lines.

### 8. The same query, one call per line

The query from example 7, laid out one call per line:

```csharp
public IReadOnlyList<string> TopCustomers(IEnumerable<Order> orders) =>
    orders
        .Where(order => order.Lines.Count > 0 && !order.Customer.IsPremium)
        .GroupBy(order => order.Customer.Email)
        .Select(group => new
        {
            Email = group.Key,
            Total = group.Sum(order => order.Lines.Sum(line => line.UnitPrice * line.Quantity)),
            Count = group.Count(),
        })
        .Where(customer => customer.Total > 1000m && customer.Count >= 3)
        .OrderByDescending(customer => customer.Total)
        .ThenBy(customer => customer.Email)
        .Take(10)
        .Select(customer => $"{customer.Email}: {customer.Total:C} in {customer.Count} orders")
        .ToList();
```

```text
Reporting/SalesReport.cs(4,1): warning DCQ0002: 18 lines duplicated from Marketing/CampaignTargets.cs:4; move the shared code to one place
```

The tokens are the same as in example 7. Only the layout decides whether the block is reported.

### 9. Copy inside the same file

`Customers/CustomerExport.cs`:

```csharp
public sealed class CustomerExport
{
    public string AllCustomers(IEnumerable<Customer> customers)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Id,Name,Email,Phone,Region,Premium");
        foreach (var customer in customers)
        {
            csv.Append(customer.Id).Append(',');
            csv.Append(Quote(customer.Name)).Append(',');
            csv.Append(Quote(customer.Email)).Append(',');
            csv.Append(Quote(customer.Phone)).Append(',');
            csv.Append(Quote(customer.Region.Name)).Append(',');
            csv.Append(customer.IsPremium ? "yes" : "no");
            csv.AppendLine();
        }

        return csv.ToString();
    }

    public string PremiumCustomers(IEnumerable<Customer> customers)
    {
        customers = customers.Where(customer => customer.IsPremium);
        var csv = new StringBuilder();
        csv.AppendLine("Id,Name,Email,Phone,Region,Premium");
        foreach (var customer in customers)
        {
            csv.Append(customer.Id).Append(',');
            csv.Append(Quote(customer.Name)).Append(',');
            csv.Append(Quote(customer.Email)).Append(',');
            csv.Append(Quote(customer.Phone)).Append(',');
            csv.Append(Quote(customer.Region.Name)).Append(',');
            csv.Append(customer.IsPremium ? "yes" : "no");
            csv.AppendLine();
        }

        return csv.ToString();
    }

    private static string Quote(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
```

```text
Customers/CustomerExport.cs(28,9): warning DCQ0002: 15 lines duplicated from Customers/CustomerExport.cs:9; move the shared code to one place
```

The match starts at `var csv`, the first statement after the line that differs.

### 10. Three copies of one helper

`Queries/CustomerQuery.cs`, `Queries/OrderQuery.cs` and `Queries/RegionQuery.cs` each have the same private helper:

```csharp
public sealed class OrderQuery(IReadOnlyList<Order> all)
{
    public IReadOnlyList<Order> Get(int page, int pageSize) => Page(all, page, pageSize);

    private static IReadOnlyList<T> Page<T>(IReadOnlyList<T> items, int page, int pageSize)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), page, "Page starts at 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "Page size must be between 1 and 100.");
        }

        var skip = (page - 1) * pageSize;
        if (skip >= items.Count)
        {
            return Array.Empty<T>();
        }

        return items.Skip(skip).Take(pageSize).ToList();
    }
}
```

```text
Queries/OrderQuery.cs(5,31): warning DCQ0002: 23 lines duplicated from Queries/CustomerQuery.cs:5; move the shared code to one place
Queries/RegionQuery.cs(5,32): warning DCQ0002: 23 lines duplicated from Queries/CustomerQuery.cs:5; move the shared code to one place
```

Both later copies are reported against `CustomerQuery.cs`, the file that sorts first; that file gets no warning.

### 11. DTO and entity with the same properties

`Api/OrderDto.cs` and `Data/OrderEntity.cs` declare the same properties:

```csharp
public sealed class OrderDto
{
    public int Id { get; set; }

    public DateTime PlacedAt { get; set; }

    public int CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerEmail { get; set; }

    public string? ShippingStreet { get; set; }

    public string? ShippingCity { get; set; }

    public string? ShippingPostcode { get; set; }

    public string? ShippingCountry { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Tax { get; set; }

    public decimal ShippingCost { get; set; }

    public decimal Total { get; set; }

    public bool IsPaid { get; set; }
}
```

```text
Data/OrderEntity.cs(4,1): warning DCQ0002: 29 lines duplicated from Api/OrderDto.cs:4; move the shared code to one place
```

Declarations count like any other code, even without logic.

### 12. Copy in generated code

`Generated/OrderServiceProxy.g.cs` is an exact copy of `OrderService` from example 1, with a header:

```csharp
// <auto-generated/>
namespace Shop.Generated;

public sealed class OrderServiceProxy
{
    public decimal CalculateTotal(Order order)
    {
        ...
    }
}
```

No warning. A file is treated as generated when it has an `<auto-generated>` header, a name ending in `.g.cs`, `.generated.cs` or `.designer.cs`, or `generated_code = true` in `.editorconfig`.

### 13. One method pasted together from two others

`Checkout/CheckoutService.cs` pastes the body of `Validate` from example 2 and the body of `CalculateTotal` from example 1 into one method:

```csharp
public sealed class CheckoutService
{
    public decimal Checkout(Customer customer, Order order)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            errors.Add("Name is required.");
        }
        else if (customer.Name.Length > 100)
        {
            errors.Add("Name must be at most 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            errors.Add("Email is required.");
        }
        else if (!customer.Email.Contains('@'))
        {
            errors.Add("Email must contain '@'.");
        }

        if (customer.Phone.Length > 20)
        {
            errors.Add("Phone must be at most 20 characters.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }

        if (order.Lines.Count == 0)
        {
            return 0m;
        }

        var subtotal = 0m;
        foreach (var line in order.Lines)
        {
            var price = line.UnitPrice * line.Quantity;
            if (line.Quantity >= 10)
            {
                price -= price * 0.05m;
            }

            subtotal += price;
        }

        if (order.Customer.IsPremium)
        {
            subtotal -= subtotal * 0.1m;
        }

        var tax = subtotal * order.Customer.Region.TaxRate;
        var shipping = subtotal >= 100m ? 0m : order.ShippingCost;
        return decimal.Round(subtotal + tax + shipping, 2);
    }
}
```

```text
Customers/RegistrationValidator.cs(5,60): warning DCQ0002: 25 lines duplicated from Checkout/CheckoutService.cs:5; move the shared code to one place
Orders/OrderService.cs(7,9): warning DCQ0002: 27 lines duplicated from Checkout/CheckoutService.cs:36; move the shared code to one place
```

Each source gets its own warning. `Checkout/` sorts first, so the new method counts as the original and both warnings land on the code it was copied from.

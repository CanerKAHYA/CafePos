namespace CafePos.Entities;

public enum TableStatus
{
    Empty = 0,
    Occupied = 1,
    Billing = 2
}

public enum OrderStatus
{
    Open = 0,
    Paid = 1,
    Cancelled = 2
}

public enum KitchenStatus
{
    Pending = 0,
    Preparing = 1,
    Ready = 2,
    Served = 3
}

public enum PaymentMethod
{
    Cash = 0,
    Card = 1,
    Mixed = 2
}

var builder = WebApplication.CreateBuilder(args);

// Налаштування CORS
builder.Services.AddCors(options => {
    options.AddPolicy("AllowAll", policy => {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();
app.UseCors("AllowAll");

// --- 1. ГЛОБАЛЬНІ ЗМІННІ СИМУЛЯЦІЇ (Всі змінні тут, нагорі) ---
DateTime simulationTime = DateTime.Today.AddHours(8).AddMinutes(45);
CoffeeQueue activeOrders = new CoffeeQueue();
var random = new Random();
int customerCounter = 1; // <-- Перенесли лічильник сюди!

// --- 2. ЛОГІКА ПЕРЕРАХУНКУ ПРІОРИТЕТІВ ---


// --- 3. API ЕНДПОІНТИ ---
app.MapGet("/api/state", () => Results.Ok(new { time = simulationTime.ToString("HH:mm"), queue = activeOrders }));

app.MapPost("/api/generate", () => {
    int chance = random.Next(1, 101);
    CustomerCategory newCategory;

    if (chance <= 5) newCategory = CustomerCategory.Emergency;
    else if (chance <= 15) newCategory = CustomerCategory.Margo;
    else if (chance <= 40) newCategory = CustomerCategory.App;
    else if (chance <= 75) newCategory = CustomerCategory.Office;
    else newCategory = CustomerCategory.Regular;

    activeOrders.Add(new CustomerOrder
    {
        Id = customerCounter++,
        Category = newCategory,
        ArrivalTime = simulationTime
    });

    activeOrders.ApplyRulesAndSort(simulationTime);
    return Results.Ok(new { time = simulationTime.ToString("HH:mm"), queue = activeOrders.ToArray() });
});

app.MapPost("/api/tick", () => {
    simulationTime = simulationTime.AddMinutes(1);
    activeOrders.ApplyRulesAndSort(simulationTime);
    return Results.Ok(new { time = simulationTime.ToString("HH:mm"), queue = activeOrders.ToArray() });
});

app.MapPost("/api/serve", () => {
    if (activeOrders.Count > 0)
    {
        activeOrders.Remove();
        activeOrders.ApplyRulesAndSort(simulationTime);
    }
    return Results.Ok(new { time = simulationTime.ToString("HH:mm"), queue = activeOrders.ToArray() });
});

// Запуск сервера
app.Run();


// --- 4. МОДЕЛІ ДАНИХ (Завжди в самому низу) ---
public enum CustomerCategory
{
    Emergency = 1,
    Margo = 2,
    App = 3,
    Office = 4,
    Regular = 5
}

public class CustomerOrder
{
    public int Id { get; set; }
    public CustomerCategory Category { get; set; }
    public DateTime ArrivalTime { get; set; }
    public int EffectivePriority { get; set; }
    public bool IsSpoiled { get; set; } = false;
}

public class QueueNode
{
    public CustomerOrder Order { get; set; }
    public QueueNode Next { get; set; } // Посилання на наступного в черзі

    public QueueNode(CustomerOrder order)
    {
        Order = order;
        Next = null;
    }
}

// Наша власна структура даних (Черга)
public class CoffeeQueue
{
    private QueueNode Head; // Початок черги
    public int Count { get; private set; }

    // Метод 1: Додавання в кінець черги
    public void Add(CustomerOrder order)
    {
        QueueNode newNode = new QueueNode(order);
        if (Head == null)
        {
            Head = newNode;
        }
        else
        {
            QueueNode current = Head;
            while (current.Next != null)
            {
                current = current.Next;
            }
            current.Next = newNode;
        }
        Count++;
    }

    // Метод 2: Обслуговування (видалення) першого клієнта
    public CustomerOrder Remove()
    {
        if (Head == null) return null;

        CustomerOrder servedOrder = Head.Order;
        Head = Head.Next; // Зсуваємо початок черги на наступного
        Count--;
        return servedOrder;
    }

    // Метод 3: Перетворення в масив (потрібно для відправки даних у JS)
    public CustomerOrder[] ToArray()
    {
        CustomerOrder[] result = new CustomerOrder[Count];
        QueueNode current = Head;
        int i = 0;
        while (current != null)
        {
            result[i] = current.Order;
            current = current.Next;
            i++;
        }
        return result;
    }

    // Метод 4: НАШ ВЛАСНИЙ АЛГОРИТМ ПЕРЕРАХУНКУ ТА СОРТУВАННЯ
    public void ApplyRulesAndSort(DateTime currentTime)
    {
        if (Head == null || Head.Next == null) return;

        // Крок А: Перевіряємо, чи є замовлення з додатку
        bool hasAppOrders = false;
        QueueNode current = Head;
        while (current != null)
        {
            if (current.Order.Category == CustomerCategory.App && !current.Order.IsSpoiled)
            {
                hasAppOrders = true;
                break;
            }
            current = current.Next;
        }

        // Крок Б: Застосовуємо твої правила до кожного вузла
        current = Head;
        bool isMorningRush = currentTime.TimeOfDay >= new TimeSpan(8, 50, 0) && currentTime.TimeOfDay <= new TimeSpan(9, 0, 0);

        while (current != null)
        {
            current.Order.EffectivePriority = (int)current.Order.Category;

            // Правило 1
            if (current.Order.Category == CustomerCategory.Margo && hasAppOrders)
                current.Order.EffectivePriority = 4;

            // Правило 2
            if (isMorningRush)
            {
                if (current.Order.Category == CustomerCategory.Office) current.Order.EffectivePriority = 3;
                if (current.Order.Category == CustomerCategory.App) current.Order.EffectivePriority = 4;
            }

            // Правило 3
            if (current.Order.Category == CustomerCategory.App && (currentTime - current.Order.ArrivalTime).TotalMinutes >= 10)
            {
                current.Order.EffectivePriority = 99;
                current.Order.IsSpoiled = true;
            }

            current = current.Next;
        }

        // Крок В: Власне сортування (використовуємо алгоритм сортування бульбашкою для списку)
        bool swapped;
        do
        {
            swapped = false;
            current = Head;
            while (current.Next != null)
            {
                bool shouldSwap = false;

                // Порівнюємо пріоритети. Якщо вони рівні - порівнюємо час прибуття
                if (current.Order.EffectivePriority > current.Next.Order.EffectivePriority)
                {
                    shouldSwap = true;
                }
                else if (current.Order.EffectivePriority == current.Next.Order.EffectivePriority &&
                           current.Order.ArrivalTime > current.Next.Order.ArrivalTime)
                {
                    shouldSwap = true;
                }

                if (shouldSwap)
                {
                    // Міняємо місцями самі замовлення (дані), не розриваючи ланцюжок вузлів
                    CustomerOrder temp = current.Order;
                    current.Order = current.Next.Order;
                    current.Next.Order = temp;
                    swapped = true;
                }
                current = current.Next;
            }
        } while (swapped);
    }
}
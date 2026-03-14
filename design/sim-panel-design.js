let queue = [];
let customerIdCounter = 1;


class client{
    constructor(type){
        this.type = type;
        switch(type)
        {
            case 'emergency service':  this.color = 'brown'; break;
            case 'margo': this.color = 'red';  break;
            case 'online': this.color = 'palevioletred'; break;
            case 'worker': this.color = 'green'; break;
            case 'passer-by': this.color = 'blue'; break;
        }
        
    }
}
// Функція створення клієнта
function spawnCustomer(priority, name, icon, isCritical = false) {
    const customer = {
        id: customerIdCounter++,
        priority: priority,
        name: name,
        icon: icon,
        timeAdded: Date.now(), // Щоб розуміти, хто прийшов раніше (для однакових пріоритетів)
        element: null // Тут будемо зберігати його HTML-кружечок
    };

    // Створюємо візуальний кружечок
    const div = document.createElement('div');
    div.className = 'customer';
    if (isCritical) div.classList.add('critical');
    div.textContent = icon;
    div.title = `${name} (Пріоритет: ${priority})`; // Підказка при наведенні мишки
    
    customer.element = div;

    // Логіка: Додаємо в масив і сортуємо
    queue.push(customer);
    sortQueue();
    
    // Візуалізація: Перемальовуємо чергу
    renderQueue();
}

// Сортування (Спочатку менша цифра пріоритету. Якщо однакові - хто прийшов раніше)
function sortQueue() {
    queue.sort((a, b) => {
        if (a.priority === b.priority) {
            return a.timeAdded - b.timeAdded; 
        }
        return a.priority - b.priority;
    });
}

// Оновлення екрану
function renderQueue() {
    const container = document.getElementById('queue-line');
    
    // Хитрість Flexbox: ми просто додаємо елементи в контейнер у відсортованому порядку.
    // Ті, що вже є там, просто змінять свою позицію!
    queue.forEach(customer => {
        // Додаємо в початок (через flex-direction: row-reverse вони будуть зліва направо)
        container.prepend(customer.element); 
    });
}

let TIME = 3000;
let simulationInterval = null; // Змінна для зберігання ID таймера

// Головна функція обслуговування (винесли логіку з setInterval в окрему функцію)
function serveNextCustomer() {
    if (queue.length === 0) return; // Немає кого обслуговувати

    const currentClient = queue.shift();
    
    const servingSpot = document.getElementById('serving-spot');
    servingSpot.innerHTML = ''; 
    servingSpot.appendChild(currentClient.element);
    
    // Анімація зникнення (залежить від TIME)
    setTimeout(() => {
        currentClient.element.style.transform = 'scale(0)';
        currentClient.element.style.opacity = '0';
        
        // Видаляємо з DOM трохи пізніше
        setTimeout(() => {
            currentClient.element.remove();
        }, TIME * 0.1); // 10% від загального часу
        
    }, TIME * 0.5); // Починаємо зникати на половині часу обслуговування
}

// Функція для (пере)запуску симуляції
function startSimulation() {
    // 1. Зупиняємо старий таймер, якщо він був
    if (simulationInterval) {
        clearInterval(simulationInterval);
    }
    
    // 2. Запускаємо новий з актуальним TIME
    simulationInterval = setInterval(serveNextCustomer, TIME);
    
    // 3. Оновлюємо швидкість CSS анімацій
    // Наприклад, якщо TIME = 3000мс, анімація = 0.3с. Якщо 1000мс -> 0.1с
    const cssSpeed = (TIME / 10000) + 's'; 
    document.documentElement.style.setProperty('--anim-speed', cssSpeed);
}

// Покращена функція зміни часу
function changeTime(newTime) {
    TIME = newTime;
    console.log(`Швидкість змінено на: ${TIME}ms`);
    
    // Одразу перезапускаємо симуляцію з новою швидкістю
    startSimulation(); 
    
    // Опціонально: одразу ж викликати обслуговування, 
    // щоб не чекати залишок старого довгого часу
    serveNextCustomer(); 
}

// Запускаємо симуляцію при старті
startSimulation();
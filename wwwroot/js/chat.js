// The AI assistant window.
// The browser talks only to our own server (/Chat/Ask), never to the AI API directly.
(function () {
    const chat = document.getElementById('chat');
    const openButton = document.getElementById('chat-open');
    const closeButton = document.getElementById('chat-close');
    const resizeButton = document.getElementById('chat-resize');
    const messages = document.getElementById('chat-messages');
    const form = document.getElementById('chat-form');
    const input = document.getElementById('chat-input');
    const sendButton = form.querySelector('button');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;

    // ----- Open and close -----

    function setOpen(isOpen) {
        chat.hidden = !isOpen;
        openButton.hidden = isOpen;
        openButton.setAttribute('aria-expanded', isOpen);
        (isOpen ? input : openButton).focus();
    }

    openButton.addEventListener('click', () => setOpen(true));
    closeButton.addEventListener('click', () => setOpen(false));
    chat.addEventListener('keydown', e => { if (e.key === 'Escape') setOpen(false); });

    // ----- Enlarge and shrink -----

    resizeButton.addEventListener('click', () => {
        const isLarge = chat.classList.toggle('large');
        resizeButton.textContent = isLarge ? 'Shrink' : 'Enlarge';
    });
    // ----- New chat -----

    // Forgets the earlier messages on the server, then clears the screen (the first bubble and the examples stay)
    document.getElementById('chat-new').addEventListener('click', async () => {
        await fetch('/Chat/NewChat', { method: 'POST', headers: { 'RequestVerificationToken': token } });

        const examples = messages.querySelector('.chat-examples');
        while (messages.lastElementChild !== examples) {
            messages.lastElementChild.remove();
        }
    });

    messages.querySelectorAll('.chat-examples button').forEach(button =>
        button.addEventListener('click', () => ask(button.textContent)));

    form.addEventListener('submit', e => {
        e.preventDefault();
        ask(input.value.trim());
    });

    // ----- Send a question -----

    async function ask(question) {
        if (!question || sendButton.disabled) return;

        input.value = '';
        sendButton.disabled = true;
        addBubble(question, 'mine');
        const waiting = addBubble('Looking through the shop...', 'waiting');

        try {
            const response = await fetch('/Chat/Ask', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ question: question })
            });
            const data = await response.json();

            if (response.ok) showAnswer(data);
            else addBubble(data.error, 'error');
        } catch {
            addBubble('The message was not sent. Check the connection and try again.', 'error');
        } finally {
            waiting.remove();
            sendButton.disabled = false;
            input.focus();
        }
    }

    // ----- Show the answer -----

    // textContent (not innerHTML) is used everywhere, so text can never run as code
    function create(tag, className, text) {
        const element = document.createElement(tag);
        if (className) element.className = className;
        if (text) element.textContent = text;
        return element;
    }

    function add(element) {
        messages.append(element);
        element.scrollIntoView({ block: 'nearest' });
        return element;
    }

    function addBubble(text, type) {
        const bubble = create('div', 'chat-bubble ' + (type || ''), text);
        bubble.dir = 'auto';
        return add(bubble);
    }

    function showAnswer(answer) {
        addBubble(answer.message);
        answer.products.forEach(product => add(answer.type === 'add'
            ? createAddCard(product, answer.quantity)
            : createProduct(product)));
        if (answer.specifications.length > 0) add(createTable(answer));
    }

    // ----- Add to cart: only after the customer presses the button -----

    function createAddCard(product, quantity) {
        const card = create('div', 'chat-add');
        const button = create('button', 'btn btn-primary btn-sm', 'Add to cart');
        button.type = 'button';
        button.addEventListener('click', () => addToCart(product.id, quantity, button));

        card.append(createProduct(product), button);
        return card;
    }

    async function addToCart(productId, quantity, button) {
        button.disabled = true;

        try {
            const response = await fetch('/Chat/AddToCart', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ productId: productId, quantity: quantity })
            });
            const data = await response.json();

            if (response.ok) {
                addBubble(data.message);
                button.textContent = 'Added';
            } else {
                addBubble(data.error, 'error');
                button.disabled = false;
            }
        } catch {
            addBubble('The product was not added. Check the connection and try again.', 'error');
            button.disabled = false;
        }
    }

    function createProduct(product) {
        const link = create('a', 'chat-product');
        link.href = '/Product/Details/' + product.id;

        const image = create('img');
        image.src = product.imageUrl;
        image.alt = '';

        const price = create('span', '', product.price + ' ');
        if (product.originalPrice) price.append(create('del', 'price-old', product.originalPrice));

        // dir = auto: Hebrew and Arabic names are shown right to left
        const details = create('div');
        details.dir = 'auto';
        details.append(create('strong', '', product.name), price, create('small', '', product.stock));

        link.append(image, details);
        return link;
    }

    function createTable(answer) {
        const table = create('table', 'chat-table');
        table.dir = 'auto';

        const header = create('tr');
        header.append(create('th'));
        answer.products.forEach(product => header.append(create('th', '', product.name)));
        table.append(header);

        answer.specifications.forEach(specification => {
            const row = create('tr');
            row.append(create('th', '', specification.name));
            specification.values.forEach(value => row.append(create('td', '', value)));
            table.append(row);
        });

        return table;
    }
})();

var token = localStorage.getItem('jwtToken');
$.ajaxSetup({
    headers: {
        'Authorization': 'Bearer ' + token
    }
});
var unreadMessageCounts = {};

async function requestNotificationPermission() {
    if ('Notification' in window) {
        const permission = await Notification.requestPermission();
        if (permission === 'granted') {
            console.log('Разрешения на уведомления получены');
        }
    }
}

requestNotificationPermission();



// Функция для получения элемента контакта по его ID (с использованием jQuery)
function getContactElement(contactId) {
    // Ищем элемент с data-contact-id, равным contactId
    return $('#contacts').find(`.user__item[data-contact-id="${contactId}"]`);
}

// Функция для обновления отображения счетчика для конкретного контакта (с использованием jQuery)
function updateMessageCountDisplay(contactId) {
    const count = unreadMessageCounts[contactId] || 0;
    const $contactElement = getContactElement(contactId); // Получаем jQuery-объект элемента контакта

    if ($contactElement.length === 0) return; // Если контакт не найден

    // Находим элемент .message-count внутри найденного контакта
    const $countSpan = $contactElement.find('.message-count');
    if ($countSpan.length === 0) return; // Если элемент счетчика не найден

    if (count > 0) {
        $countSpan.text(count); // Устанавливаем текст (цифру)
        $countSpan.addClass('has-messages'); // Показываем кружок
    } else {
        $countSpan.text(''); // Очищаем текст
        $countSpan.removeClass('has-messages'); // Скрываем кружок
    }
}

// --- Функция для маркировки сообщений как прочитанных ---
function markMessagesAsRead(messageId, contactId) {
    // Визуально удаляем класс 'unread' из DOM
    //const $messageElement = $('#msg-3');
    //const $messageElement = $('#' + messageId + ');
    const $messageElement = $(`#${messageId}`);
    //`#chat-container .message[data-message-id="${messageId}"]`
    if ($messageElement.length > 0) {
        $messageElement.removeClass('unread');
        // Останавливаем слежку за этим сообщением, если оно было в observer
        messageObserver.unobserve($messageElement[0]);
    }


    if (unreadMessageCounts.hasOwnProperty(contactId)) {
        unreadMessageCounts[contactId]--;
        updateMessageCountDisplay(contactId); // Обновляем UI, чтобы скрыть кружок
        //if(unreadMessageCounts[contactId] == 0){}
    }
}

// ----- IntersectionObserver -----
var messageObserver = new IntersectionObserver((entries, observer) => {
    entries.forEach(entry => {
        // Проверяем, если элемент видим И имеет класс 'unread'
        if (entry.isIntersecting && entry.target.classList.contains('unread')) {
            const $messageElement = $(entry.target);
            //const messageId = $messageElement.data('id');
            const messageId = $messageElement[0].id;
            //const contactId = $messageElement.data('sender-id'); // Или contact_id

            // Находим элемент с классом active внутри .user__item
            const activeContact = $('.user__item').has('li.active');

            // Получаем data-contact-id
            const contactId = activeContact.data('contact-id');

            // Помечаем как прочитанное
            markMessagesAsRead(messageId, contactId);

        }
    });
}, {
    root: document.querySelector('#chat-container'), // Контейнер прокрутки
    threshold: 0.5 // Срабатывает, когда видно хотя бы 50% элемента
});



// Функция инициализации
function initializeContacts() {
    $('#contacts .user__item').each(function () {
        const contactId = $(this).data('contact-id');

        if (!unreadMessageCounts.hasOwnProperty(contactId)) {
            unreadMessageCounts[contactId] = 0;
        }
        updateMessageCountDisplay(contactId);
    });
}

// --- Обработка получения нового сообщения (пример) ---
function handleNewMessage(messageData) {
    // messageData - это объект, который вы получили, например:
    // { id: 10, sender_id: 5, receiver_id: 1, message: "Привет!", status: 1, created_at: "..." }

    const contactId = messageData.sender_id; // Предполагаем, что sender_id - это ID контакта

    // Увеличиваем счетчик непрочитанных для отправителя
    if (unreadMessageCounts.hasOwnProperty(contactId)) {
        unreadMessageCounts[contactId]++;
    } else {
        // Если контакт появился впервые (например, новое сообщение от неизвестного),
        // инициализируем его счетчик
        unreadMessageCounts[contactId] = 1;
    }

    // Обновляем отображение на странице
    updateMessageCountDisplay(contactId);
}


function setContactStatus(contact_id, status) {
    var contactObj = $('#contacts .contact-' + contact_id);
    if (status == 1) {
        contactObj.find('.status-bar').addClass('active');
    } else if (status == 0) {
        contactObj.find('.status-bar').removeClass('active');
    }
}

$(function () {
    //window.notifications = new MessageNotifications();
    //console.log('notifications инициализирован:', window.notifications);
    const options = {
        timeZone: 'Europe/Moscow', // Или 'Asia/Yekaterinburg' и т.п.
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
        year: 'numeric',
        month: '2-digit',
        day: '2-digit'
    };
    //var user_name = '@Model';
    var user_name = window.currentUserName;//'@ViewBag.currentUser.name';
    var user_id = window.currentUserId;//'@ViewBag.currentUser.id';


    var protocol = location.protocol === "https:" ? "wss:" : "ws:";
    var wsUri = protocol + "//" + window.location.host + '?user_id=' + user_id
        + '&token=' + encodeURIComponent(token);


    var socket = new WebSocket(wsUri);
    socket.onopen = e => {
        console.log("socket opened", e);
    };

    socket.onclose = function (e) {
        console.log("socket closed", e);
    };

    socket.onmessage = function (e) {
        console.log(e);
        //$('#msgs').append(e.data + '<br/>');
        const parts = e.data.split(':');

        if (parts[0] == "status") {
            setContactStatus(parts[2], parts[1]);
        }
        else {
            var msg_obj = {
                "id": parts[3],
                "sender_id": parts[0],
                "receiver_id": parts[1],
                "message": parts[2],
                "status": 1
            };
            if (msg_obj.receiver_id == currentContact.id || msg_obj.sender_id == currentContact.id) {
                displayMessage(msg_obj, true);
            }
            handleNewMessage(msg_obj);


            if (msg_obj.sender_id != currentUserId) {
                // Воспроизводим звук
                playNotificationSound();

                //браузерное уведомление
                showBrowserNotification(parts[2]);
                //window.notifications.addNotification(parts[2]);
            }
            
        }


    };

    socket.onerror = function (e) {
        console.error(e.data);
    };

    $('#logOutLink').on('click', function (e) {
        //socket.send("logout:" + user_id);
        //var user_id = '@ViewBag.currentUser.id';
        e.preventDefault(); // отменяем переход по #
        //window.location.href = '/logout/' + user_id; // путь к вашему методу в контроллере
        $.get("/logout/" + user_id).done(function (response) {
            $('body').html(response); // Заменяем ВСЁ содержимое body
            //$('#app-content').html(response);
        }).fail(function () {
                alert('Ошибка загрузки чата');
            });;
        socket.close();
    });


    ///////////////////Sending Messages/////////////////////
    $('#sendMessage').click(function () {

        if ($('#msg_box').text().trim() === "") {
            alert("message cannot be empty!!!!");
            return; // Прерываем выполнение, запрос не уйдет
        }
        var message = {
            message: $('#msg_box').text(),
            receiver_id: currentContact.id,
            sender_id: user_id,
            created_at: new Date() //.toLocaleString()
        };

        //var message = user_name + ": " + $('#msg_box').val();
        socket.send(JSON.stringify(message));
        $('#msg_box').text('');
    });

    $('#msg_box').keypress(function (e) {
        if (e.which === 13 && !e.shiftKey) {
            e.preventDefault();
            $('#sendMessage').click();
        }
    });

    function showBrowserNotification(message) {
        if (Notification.permission === 'granted') {
            new Notification('Новое сообщение', {
                body: `${message}`,
                icon: 'pig1.png',
                //tag: 'pigchat-notification'
            });
        }
    }
    function playNotificationSound() {
        const audio = new Audio('/Content/solitary-cry-of-a-pig.mp3');
        audio.play().catch(e => console.log('Звук заблокирован'));
    }

    window.addEventListener('beforeunload', function (event) {
        var user_id = window.currentUserId;//'@ViewBag.currentUser.id';
        const url = '/logout/' + user_id; // Ваш HTTP эндпоинт
        const statusData = JSON.stringify({ userId: user_id, status: 'offline' });
        socket.close();
        // Проверяем, поддерживается ли sendBeacon
        if (navigator.sendBeacon) {
            if (navigator.sendBeacon(url, statusData)) {
                console.log("Статус offline отправлен через sendBeacon (HTTP POST).");
            } else {
                console.error("sendBeacon не смог отправить данные.");
            }
        } else {
            console.warn("navigator.sendBeacon не поддерживается. Статус offline может не успеть отправиться.");
        }

    });

});


function throttle(callback, wait, context = this) {
    let timeout = null
    let callbackArgs = null

    const later = () => {
        callback.apply(context, callbackArgs)
        timeout = null
    }

    return function () {
        if (!timeout) {
            callbackArgs = arguments
            timeout = setTimeout(later, wait)
        }
    }
}


var currentContact = null; // Holds contact currently being chatted with
var socketId = null;
var currentconversationChannel = null;//pusher.subscribe('chat-' + @ViewBag.currentUser.id );
var conversationChannelName = null;
var newMessageTpl = `
    <div>
        <div id="msg-{{id}}" class="row __chat__par__{{unread}}">
            <div class="__chat__">
                <p>{{body}}</p>
                <p class="delivery-status">Delivered</p>
            </div>
        </div>
    </div>`;


/////////////////////////////////
//const chatAppChannel = pusher.subscribe('presence-chat');


function displayMessage(message_obj, isUnread) {
    const msg_id = message_obj.id;
    const msg_body = message_obj.message;
    let template = $(newMessageTpl).html();
    template = template.replace("{{id}}", msg_id);
    template = template.replace("{{body}}", msg_body);
    if (isUnread) {
        template = template.replace("{{unread}}", " unread");
    }
    else {
        template = template.replace("{{unread}}", "");
    }
    template = $(template);
    if (message_obj.sender_id == window.currentUserId) {
        template.find('.__chat__').addClass('from__chat');
    } else {
        template.find('.__chat__').addClass('receive__chat');
    }
    if (message_obj.status == 1) {
        template.find('.delivery-status').show();
    }
    $('.chat__main').append(template);
    messageObserver.observe(template[0]);
}
// get chat data
function getChat(contact_id) {
    $.get("/contact/conversations/" + contact_id)
        .done(function (resp) {
            let chat_data = resp.data || [];
            loadChat(chat_data);
        });
}
//load chat data into view
function loadChat(chat_data) {
    chat_data.forEach(function (data) {
        displayMessage(data);
    });

    $('.chat__body').show();
    $('.__no__chat__').hide();
}

function clearChatBox(chat_data) {
    $('.chat__main').empty();
}




// select contact to chat with
$('.user__item').click(function (e) {
    e.preventDefault();
    currentContact = {
        id: $(this).data('contact-id'),
        name: $(this).data('contact-name'),
    };
    if (conversationChannelName) {
        //pusher.unsubscribe( conversationChannelName );
    }
    conversationChannelName = getConvoChannel((window.currentUserId * 1), (currentContact.id * 1));
    //currentconversationChannel = pusher.subscribe(conversationChannelName);
    //bind_client_events();

    if (currentContact.id && unreadMessageCounts.hasOwnProperty(currentContact.id)) {
        unreadMessageCounts[currentContact.id] = 0;
        updateMessageCountDisplay(currentContact.id);
    }

    $('#contacts').find('li').removeClass('active');
    $('#contacts .contact-' + currentContact.id).find('li').addClass('active');
    clearChatBox();
    getChat(currentContact.id);
});
function getConvoChannel(user_id, contact_id) {
    if (user_id > contact_id) {
        return 'private-chat-' + contact_id + '-' + user_id;
    }
    return 'private-chat-' + user_id + '-' + contact_id;
}

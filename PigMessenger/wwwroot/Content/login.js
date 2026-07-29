document.getElementById('login').addEventListener('submit', function (e) {
    const passwordField = document.getElementById('password');
    const passwordValue = passwordField.value.trim();

    const loginField = document.getElementById('user_name');
    const loginValue = loginField.value.trim();

    e.preventDefault(); // Отменяем отправку
    if (passwordValue === '' || loginValue === '') {
        //e.preventDefault(); // Отменяем отправку
        alert('Пароль не может быть пустым!');
        passwordField.focus(); // Устанавливаем фокус на поле
    }
    else if (loginValue === '') {
        //e.preventDefault(); // Отменяем отправку
        alert('user name не может быть пустым!');
        loginField.focus(); // Устанавливаем фокус на поле
    }
    else {
        $.post('/login', {
            user_name: loginValue,
            password: passwordValue
        }).done(function (response) {
            const token = response.token;

            // Сохраняем токен (опционально)
            localStorage.setItem('jwtToken', token);

            // Устанавливаем глобальный заголовок для всех последующих AJAX‑запросов
            $.ajaxSetup({
                headers: {
                    'Authorization': 'Bearer ' + token
                }
            });

            // Перенаправляем на /chat
            //window.location.href = '/chat';

            $.get('/chat')
                .done(function (response) {
                    // Заменяем содержимое контейнера
                    //$('#main-container').html(response);
                    $('body').html(response); // Заменяем ВСЁ содержимое body
                    //$('#app-content').html(response);
                    
                })
                .fail(function () {
                    alert('Ошибка загрузки чата');
                });


        }).fail(function (xhr, textStatus, errorThrown) {
            if (xhr.status === 409) {
                var errorData = xhr.responseJSON;
                alert(errorData.message || 'Пользователь с таким логином уже существует');
                // Показываем форму восстановления пароля или другие опции
            } else {
                alert('Произошла ошибка: ' + xhr.statusText);
            }
        });
    }
    

});

$('#CreateNewUser').click(function () {
    /*
    $.post(
        '/create', // URL сервера
        {
            user_name: $('#user_name').val(),
            password: $('#password').val()
        },
        function (response) {
            // Обработчик успешного ответа
            console.log('Успех:', response);
            //$('#result').html('Авторизация успешна!');
        }
    ).fail(function (xhr, status, error) {
        // Обработчик ошибки
        console.error('Ошибка:', error);
        //$('#result').html('Ошибка авторизации');
    });
    */
    var user_name = $('#user_name').val();
    var psw = $('#password').val();

    if (user_name.trim() === "" || psw.trim() == "") {
        alert("user-name or password cannot be empty!!!!");
        return; // Прерываем выполнение, запрос не уйдет
    }

    $.post('/create', {
        user_name: user_name,
        password: psw
    })
        .done(function (response, textStatus, xhr) {
            if (xhr.status === 201) {
                alert('Регистрация успешна! Добро пожаловать! Теперь введите сохраненный логин и пароль и нажмите Enter!');
                // Перенаправление или другие действия
            }
        })
        .fail(function (xhr, textStatus, errorThrown) {
            if (xhr.status === 409) {
                var errorData = xhr.responseJSON;
                alert(errorData.message || 'Пользователь с таким логином уже существует');
                // Показываем форму восстановления пароля или другие опции
            } else {
                alert('Произошла ошибка: ' + xhr.statusText);
            }
        });


});
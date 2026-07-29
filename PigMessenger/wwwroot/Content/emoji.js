$(document).ready(function () {
    var $msgBox = $('#msg_box');
    var $emojiPickerBtn = $('#emojiPickerBtn');
    var $emojiPanel = $('#emojiPanel');
    var $addImageBtn = $('#addImageBtn');
    var $imageFileInput = $('#imageFileInput');
    var $imagePreviewContainer = $('#imagePreviewContainer');

    const emojis = [
        '😀', '😂', '😍', '😊', '😎', '👍', '👎', '❤️', '🚀', '💡',
        '🤔', '😅', '😉', '😋', '😇', '😌', '🤩', '🥳', '😏', '😐',
        '😒', '😢', '😭', '😠', '😡', '🤬', '🤯', '😱', '😳', '😴',
        '😪', '😵', '😷', '🤒', '🤕', '🤑', '🤠', '😈', '👿', '👹',
        '👺', '🤡', '👻', '💀', '👽', '👾', '🤖', '💩', '🌍', '🌎',
        '🌏', '🌟', '⭐', '🌈', '🔥', '💯', '✅', '❌', '💯', '🐷'
    ];

    // 1. Заполнение панели смайликами
    emojis.forEach(emoji => {
        const $emojiBtn = $('<button></button>')
            .text(emoji)
            .addClass('emoji-btn')
            .on('click', function () {
                insertEmoji(emoji);
            });
        $emojiPanel.append($emojiBtn);
    });

    // 2. Показать/скрыть панель смайликов
    $emojiPickerBtn.on('click', function (e) {
        e.stopPropagation();
        $emojiPanel.toggle();
    });

    // 3. Скрывать панель, если кликнули вне неё
    $(document).on('click', function (e) {
        if (!$emojiPickerBtn.is(e.target) && !$emojiPanel.is(e.target) && !$emojiPanel.has(e.target).length) {
            $emojiPanel.hide();
        }
    });

    // 4. Функция вставки смайлика в contenteditable
    function insertEmoji(emoji) {
        const selection = window.getSelection();
        if (!selection.rangeCount) return;

        const range = selection.getRangeAt(0);
        range.deleteContents();

        // Создаём текстовый узел для смайлика
        const textNode = document.createTextNode(emoji);
        range.insertNode(textNode);

        // Перемещаем курсор после вставленного смайлика
        range.setStartAfter(textNode);
        range.collapse(true);
        selection.removeAllRanges();
        selection.addRange(range);

        $msgBox.focus();
    }

    // --- Реализация плейсхолдера для contenteditable ---
    const placeholderText = $msgBox.attr('placeholder');

    function updatePlaceholder() {
        if ($msgBox.text().trim() === '' && $msgBox.children().length === 0) {
            $msgBox.html(`<i class="placeholder">${placeholderText}</i>`);
        } else if ($msgBox.find('.placeholder').length) {
            $msgBox.find('.placeholder').remove();
        }
    }

    $msgBox.on('input focus', updatePlaceholder);
    $msgBox.on('blur', function () {
        updatePlaceholder();
    });
    updatePlaceholder(); // Инициализация при загрузке

    // --- Обработчик кнопки "Добавить картинку" ---
    $addImageBtn.on('click', function () {
        $imageFileInput.click();
    });

    // --- Обработчик выбора файла ---
    $imageFileInput.on('change', function (event) {
        const files = event.target.files;
        if (!files || files.length === 0) return;

        const file = files[0];
        if (file.type.startsWith('image/')) {
            const reader = new FileReader();

            reader.onload = function (e) {
                const imageUrl = e.target.result;

                // Создаём элемент <img>
                const $img = $('<img>')
                    .attr('src', imageUrl)
                    .attr('alt', 'Вставленное изображение')
                    .css({
                        maxWidth: '200px',
                        maxHeight: '200px',
                        display: 'inline-block',
                        margin: '0 5px',
                        verticalAlign: 'middle'
                    });

                insertNodeAtCursor($msgBox[0], $img[0]);
                $msgBox.focus();
            };

            reader.onerror = function (error) {
                console.error("Ошибка при чтении файла:", error);
                alert('Не удалось прочитать изображение.');
            };

            reader.readAsDataURL(file);
        } else {
            alert('Пожалуйста, выберите изображение.');
        }

        event.target.value = null; // Сброс input
    });

    // --- Функция для вставки узла DOM в contenteditable в позицию курсора ---
    function insertNodeAtCursor(editableDiv, node) {
        const selection = window.getSelection();
        if (!selection.rangeCount) return false;

        const range = selection.getRangeAt(0);
        range.deleteContents();
        range.insertNode(node);

        // Перемещаем курсор после вставленного узла
        range.setStartAfter(node);
        range.collapse(true);
        selection.removeAllRanges();
        selection.addRange(range);
    }
});
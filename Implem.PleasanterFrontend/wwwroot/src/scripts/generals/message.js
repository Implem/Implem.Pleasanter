import { outsideUserContentViewers } from './_data.js';

$p.setMessage = function (target, value) {
    var message = JSON.parse(value);
    var $control =
        target !== undefined
            ? target.split('_')[0] === 'row'
                ? $('[data-id="' + target.split('_')[1] + '"]')
                : $(target)
            : $('.message-dialog:visible');
    if ($control.prop('tagName') === 'TR') {
        let $body = $(
            $('<tr/>')
                .addClass('message-row')
                .append(
                    $('<td/>')
                        .attr('colspan', $control.find('td').length)
                        .append(
                            $('<span/>').addClass('body').addClass(message.Css).text(message.Text)
                        )
                )
        );
        $control.after($body);
        $('html,body').animate({
            scrollTop: $control.offset().top - 50
        });
    } else {
        let $body = $(
            $('<div/>').append(
                $('<span/>').addClass('body').addClass(message.Css).text(message.Text)
            )
        );
        if ($control.length === 0 || target == '#Message') {
            $body.find('span').append($('<span/>').addClass('ui-icon ui-icon-close close'));
        }
        if ($control.length === 0) {
            $('#Message').append($body);
        } else {
            $control.append($body);
        }
    }
};

$p.setErrorMessage = function (error, target) {
    var data = {};
    data.Css = 'alert-error';
    data.Text = $p.display(error);
    $p.clearMessage();
    $p.setMessage(target, JSON.stringify(data));
};

$p.clearMessage = function () {
    // 本文の閲覧表示の中の要素は、class に message を含んでも、メッセージの欄ではない
    outsideUserContentViewers($('[class*="message"]')).html('');
};

$p.setServerErrorMessage = function (responseJSON) {
    if (!responseJSON || !Array.isArray(responseJSON)) {
        return false;
    }
    var tryParse = function (value) {
        if (typeof value !== 'string') {
            return null;
        }
        try {
            return JSON.parse(value);
        } catch (e) {
            return null;
        }
    };
    $p.clearMessage();
    var messages = responseJSON.filter(function (i) {
        if (!i || i.Method !== 'Message') {
            return false;
        }
        var parsed = tryParse(i.Value);
        return parsed != null && parsed.Css === 'alert-error';
    });
    var logs = responseJSON.filter(i => i && i.Method === 'Log');
    if (logs.length) {
        logs.forEach(log => {
            console.log(log.Value ?? '');
        });
    }
    if (!messages.length) {
        return false;
    }
    if ($('.message-dialog:visible').length) {
        messages.forEach(function (message) {
            $p.setMessage('.message-dialog:visible', message.Value);
        });
    } else if ($('#Message').length) {
        messages.forEach(function (message) {
            $p.setMessage('#Message', message.Value);
        });
    } else {
        return false;
    }
    return true;
};

$p.getFormId = function ($control) {
    return $control.closest('form').attr('id');
};

$p.clear = function ($control) {
    var controlId = $control.attr('id');
    var data = $p.getData($control);
    switch ($control.prop('tagName')) {
        case 'INPUT':
            switch ($control.prop('type')) {
                case 'checkbox':
                    $control.prop('checked', false);
                    break;
                case 'text':
                    $control.val('');
                    break;
            }
            break;
        case 'SELECT':
            if ($control.attr('multiple')) {
                $control
                    .addClass('no-postback')
                    .multiselect('uncheckAll')
                    .removeClass('no-postback');
            } else {
                $control.val('');
            }
            break;
    }
    $p.clearData(controlId, data);
};

$p.outsideDialog = function ($control) {
    if (!$control.attr('accesskey')) {
        return false;
    }
    var dialogs = $('.ui-dialog:visible').map(function (i, e) {
        return $('#' + e.getAttribute('aria-describedby'));
    });
    return (
        dialogs.length !== 0 &&
        dialogs.filter(function (i, e) {
            return $control.closest(e).length === 1;
        }).length === 0
    );
};

$p.syncSend = function ($control, formId) {
    return $p.send($control, formId, false);
};

// formAction: フォームの action の代わりに使う送信先（_action_ を含む）。省略するとフォームの action へ送る。
$p.send = function ($control, formId, _async, clearMessage, formAction) {
    if ($p.outsideDialog($control)) return false;
    if ($control.hasClass('no-send')) return false;
    $p.store.$form = formId !== undefined ? $('#' + formId) : $control.closest('form');
    if (!$p.store.$form.length && $control[0] && $control[0].form) $p.store.$form = $($control[0].form);
    var action = $control.attr('data-action');
    var methodType = $control.attr('data-method');
    if ($p.before_setData($p.eventArgs(null, methodType, null, $control, _async)) === false) {
        return false;
    }
    var data = $p.getData($p.store.$form);
    if ($p.after_setData($p.eventArgs(null, methodType, data, $control, _async)) === false) {
        return false;
    }
    const actionUrl = formAction !== undefined ? formAction : $p.store.$form.attr('action');
    var url =
        action !== undefined ? actionUrl.replace('_action_', action.toLowerCase()) : location.href;
    url = $p.addAuthenticationByMailParameter(url);
    var fieldSetTab = $('li[role="tab"][aria-selected=true][aria-controls^=FieldSetTab]');
    var selectedTabIndex = fieldSetTab.parent().children().index(fieldSetTab);
    if (selectedTabIndex > 0) {
        url = $p.addUrlParameter(url, 'TabIndex', selectedTabIndex);
    }
    _async = _async !== undefined ? _async : true;
    if (methodType !== 'get') {
        data.ControlId = $control.attr('id');
    }
    if ($control.hasClass('validate')) {
        if ($p.before_validate($p.eventArgs(url, methodType, data, $control, _async)) === false) {
            return false;
        }
        $p.formValidate($p.store.$form, $control);
        if (!$p.store.$form.valid()) {
            $p.setValidationError($p.store.$form);
            $p.setErrorMessage('ValidationError');
            if ($p.data.MainForm && $p.data.MainForm.ControlId) {
                delete $p.data.MainForm.ControlId;
            }
            if (!$control.closest('.ui-dialog')) {
                $('html,body').animate({
                    scrollTop: $('.error:first').offset().top
                });
            }
            return false;
        }
        if ($p.after_validate($p.eventArgs(url, methodType, data, $control, _async)) === false) {
            return false;
        }
    }
    if (methodType !== 'get') {
        $p.setMustData($p.store.$form, action);
    }
    if (methodType !== undefined) {
        return $p.ajax(
            url,
            methodType,
            methodType !== 'get' ? data : null,
            $control,
            _async,
            clearMessage
        );
    }
};

$p.setFormChanged = function ($control) {
    if (!$control.hasClass('not-set-form-changed')) {
        $p.formChanged = true;
    }
};

$p.addUrlParameter = function (url, key, value) {
    return url + ((url + '').indexOf('?') > -1 ? '&' : '?') + key + '=' + value;
};

$p.throttle = (function () {
    var lastTime = 0;
    return function (action, interval) {
        if (lastTime + interval <= new Date().getTime()) {
            lastTime = new Date().getTime();
            action();
        }
    };
})();

$p.debounce = (function () {
    let timer;
    return function (action, interval) {
        clearTimeout(timer);
        timer = setTimeout(function () {
            action();
        }, interval);
    };
})();

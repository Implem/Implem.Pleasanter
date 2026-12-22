import { outsideUserContentViewers } from './_data.js';

$p.setGrid = function () {
    $p.pageObserve('Grid');
};
$p.setDashboardGrid = function () {
    // ダッシュボードの一覧のパーツの表 (Grid_<パーツの ID>) だけを対象にする。
    // 表のセルの中の、本文の閲覧表示の要素は除く
    const $elementsWithGridId = outsideUserContentViewers(
        $('.dashboard-index-container [id^="Grid_"]')
    ).filter(function () {
        return /^Grid_\d+$/.test(this.id);
    });
    $elementsWithGridId.each(function (_, element) {
        $(element)
            .closest('.grid-stack-item')
            .on('scroll resize', function () {
                $p.dashboardPaging(element.id, $(element).closest('.grid-stack-item'));
            });
    });
};

$p.openEditorDialog = function (id) {
    $p.data.DialogEditorForm = {};
    $('#EditorDialog').dialog({
        modal: true,
        width: '90%',
        resizable: false,
        open: function () {
            $('#EditorLoading').val(0);
            $p.initRelatingColumn();
        },
        close: function () {
            $('#EditInDialogBody').empty();
        }
    });
};

$p.editOnGrid = function ($control, val) {
    if (val === 0) {
        if (!$p.confirmReload()) return false;
    }
    $('#EditOnGrid').val(val);
    $p.send($control);
};

$p.newOnGrid = function ($control) {
    $p.send($control, 'MainForm');
    $(window).scrollTop(0);
};

$p.copyRow = function ($control) {
    $p.getData($control).OriginalId = $control.closest('.grid-row').attr('data-id');
    $p.send($control);
    $(window).scrollTop(0);
};

$p.cancelNewRow = function ($control) {
    $p.getData($control).CancelRowId = $control.closest('.grid-row').attr('data-id');
    $p.send($control);
};

$p.selectedIds = function () {
    var $form = $('#MainForm');
    var url = $form.attr('action').replace('_action_', 'SelectedIds');
    var ret;
    if ($('#Token').length) {
        $p.data.MainForm.Token = $('#Token').val();
    }
    $.ajax({
        url: url,
        type: 'post',
        async: false,
        cache: false,
        data: $p.data.MainForm,
        dataType: 'json'
    })
        .done(function (json, textStatus, jqXHR) {
            ret = json;
        })
        .fail(function (jqXHR, textStatus, errorThrown) {
            ret = -1;
        });
    return ret;
};

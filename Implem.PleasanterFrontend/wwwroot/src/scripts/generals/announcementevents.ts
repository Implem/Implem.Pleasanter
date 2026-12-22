$(() => {
    // お知らせの帯(#AnnouncementModule)の中で、close-announcement のクラスと data-id を持つ要素を
    // 押したら、そのお知らせを閉じる。本文に onClick を書かなくても、閉じるボタンとして動く。
    // 閉じる要素やその中の要素がリンクでも、既定の動きを止めるので、リンク先へ移らず URL も変わらない。
    // document に付けたリンクの click の処理は伝わりを止めるので、それより先に動くよう body に付ける
    $(document.body).on('click', '#AnnouncementModule .close-announcement[data-id]', (event: JQuery.TriggeredEvent) => {
        event.preventDefault();
        $p.closeAnnouncement($(event.currentTarget));
    });
});

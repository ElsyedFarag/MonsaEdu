import * as signalR from "@microsoft/signalr";
import { tokenStorage } from "../api/client";
import type { MessageItem } from "../../types/message";

// عنوان الـ Backend بدون /api (الهَب مثبّت على /hubs/chat مش تحت /api)
const apiBaseUrl = import.meta.env.VITE_API_URL ?? "https://localhost:5001/api";
const hubUrl = `${apiBaseUrl.replace(/\/api\/?$/, "")}/hubs/chat`;

let connection: signalR.HubConnection | null = null;

// بيرجّع اتصال SignalR واحد لكل التبويب (Singleton) - بيتصل بس أول مرة، وبعد كده بيرجّع نفس الاتصال
export function getChatConnection(): signalR.HubConnection {
  if (connection) return connection;

  connection = new signalR.HubConnectionBuilder()
    .withUrl(hubUrl, {
      accessTokenFactory: () => tokenStorage.getAccessToken() ?? "",
    })
    .withAutomaticReconnect()
    .build();

  connection.start().catch(() => {
    // لو فشل الاتصال (مثلًا السيرفر لسه بيشتغل)، الرسائل هتفضل شغالة عادي عن طريق الـ API العادي
    // وهتظهر بعد ما المستخدم يفتح المحادثة، بس من غير التحديث الفوري لحد ما يعيد المحاولة تلقائيًا
  });

  return connection;
}

export function onNewMessage(handler: (message: MessageItem) => void) {
  const conn = getChatConnection();
  conn.on("newMessage", handler);
  return () => conn.off("newMessage", handler);
}

export function stopChatConnection() {
  connection?.stop();
  connection = null;
}

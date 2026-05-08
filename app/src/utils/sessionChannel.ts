export type SessionChannelMessageType =
  | 'session-signout'
  | 'session-timeout-expired'
  | 'session-keepalive'

export interface SessionChannelMessage {
  type: SessionChannelMessageType
  sourceTabId: string
  occurredAtUtc: string
}

export interface SessionChannel {
  publish: (message: SessionChannelMessage) => void
  close: () => void
}

const channelName = 'propeliq.session.channel.v1'

export function createSessionChannel(
  onMessage: (message: SessionChannelMessage) => void,
): SessionChannel {
  if (typeof window === 'undefined' || typeof BroadcastChannel === 'undefined') {
    return {
      publish: () => {},
      close: () => {},
    }
  }

  const channel = new BroadcastChannel(channelName)

  channel.onmessage = (event: MessageEvent<SessionChannelMessage>) => {
    if (!event.data || !event.data.type) {
      return
    }

    onMessage(event.data)
  }

  return {
    publish: (message: SessionChannelMessage) => {
      channel.postMessage(message)
    },
    close: () => {
      channel.close()
    },
  }
}

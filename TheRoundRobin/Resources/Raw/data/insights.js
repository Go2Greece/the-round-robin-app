/* Insight documents: one per daily insight. "template" names the in-app template; "content" is the data it draws.
   Sample data bundled with this test build, shaped like the documents the backend will serve from MongoDB Atlas. */
RR.data.insights = {
 "f5-oneconnect": {
  "_id": "f5-oneconnect",
  "vendorId": "f5",
  "vendor": "F5 BIG-IP",
  "product": "LTM",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "90 sec",
  "title": "Understanding OneConnect",
  "template": "connection-flow",
  "content": {
   "duration": 80,
   "labels": {
    "client": "CLIENT SIDE",
    "server": "SERVER SIDE",
    "showAt": 9.5
   },
   "clients": [
    {
     "id": "a",
     "name": "Client A",
     "address": "10.1.1.11",
     "appearAt": 0.5,
     "link": {
      "startAt": 10,
      "upAt": 13
     },
     "active": [
      10,
      25
     ]
    },
    {
     "id": "b",
     "name": "Client B",
     "address": "10.1.1.12",
     "appearAt": 2,
     "link": {
      "startAt": 40,
      "upAt": 43
     },
     "active": [
      40,
      55
     ]
    },
    {
     "id": "c",
     "name": "Client C",
     "address": "10.1.1.13",
     "appearAt": 3.5,
     "link": {
      "startAt": 55,
      "upAt": 58
     },
     "active": [
      55,
      70
     ]
    }
   ],
   "proxy": {
    "name": "BIG-IP",
    "listener": "vs_web :443",
    "profile": "+ oneconnect",
    "appearAt": 5.5,
    "processing": [
     [
      45.5,
      47
     ],
     [
      60.5,
      62
     ]
    ],
    "profileHighlight": [
     [
      25,
      40
     ]
    ],
    "idleFrom": 22
   },
   "server": {
    "name": "Pool member",
    "address": "10.2.0.21:80",
    "appearAt": 7.5,
    "link": {
     "startAt": 15,
     "upAt": 18
    },
    "inUse": [
     [
      18,
      22
     ],
     [
      47,
      51.5
     ],
     [
      62,
      66.5
     ]
    ],
    "highlight": [
     [
      25,
      40
     ]
    ],
    "noteFrom": 25,
    "noteIdle": "Kept open, idle",
    "noteBusy": "In use"
   },
   "packets": [
    {
     "start": 10,
     "end": 11,
     "link": "a",
     "dir": "in",
     "label": "SYN"
    },
    {
     "start": 11,
     "end": 12,
     "link": "a",
     "dir": "out",
     "label": "SYN-ACK"
    },
    {
     "start": 12,
     "end": 13,
     "link": "a",
     "dir": "in",
     "label": "ACK"
    },
    {
     "start": 13,
     "end": 15,
     "link": "a",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 15,
     "end": 16,
     "link": "server",
     "dir": "in",
     "label": "SYN"
    },
    {
     "start": 16,
     "end": 17,
     "link": "server",
     "dir": "out",
     "label": "SYN-ACK"
    },
    {
     "start": 17,
     "end": 18,
     "link": "server",
     "dir": "in",
     "label": "ACK"
    },
    {
     "start": 18,
     "end": 20,
     "link": "server",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 20,
     "end": 22,
     "link": "server",
     "dir": "out",
     "label": "200 OK"
    },
    {
     "start": 22,
     "end": 24.5,
     "link": "a",
     "dir": "out",
     "label": "200 OK"
    },
    {
     "start": 40,
     "end": 41,
     "link": "b",
     "dir": "in",
     "label": "SYN"
    },
    {
     "start": 41,
     "end": 42,
     "link": "b",
     "dir": "out",
     "label": "SYN-ACK"
    },
    {
     "start": 42,
     "end": 43,
     "link": "b",
     "dir": "in",
     "label": "ACK"
    },
    {
     "start": 43,
     "end": 45.5,
     "link": "b",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 47,
     "end": 49,
     "link": "server",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 49,
     "end": 51.5,
     "link": "server",
     "dir": "out",
     "label": "200 OK"
    },
    {
     "start": 51.5,
     "end": 54,
     "link": "b",
     "dir": "out",
     "label": "200 OK"
    },
    {
     "start": 55,
     "end": 56,
     "link": "c",
     "dir": "in",
     "label": "SYN"
    },
    {
     "start": 56,
     "end": 57,
     "link": "c",
     "dir": "out",
     "label": "SYN-ACK"
    },
    {
     "start": 57,
     "end": 58,
     "link": "c",
     "dir": "in",
     "label": "ACK"
    },
    {
     "start": 58,
     "end": 60.5,
     "link": "c",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 62,
     "end": 64,
     "link": "server",
     "dir": "in",
     "label": "GET /"
    },
    {
     "start": 64,
     "end": 66.5,
     "link": "server",
     "dir": "out",
     "label": "200 OK"
    },
    {
     "start": 66.5,
     "end": 69,
     "link": "c",
     "dir": "out",
     "label": "200 OK"
    }
   ],
   "captions": [
    {
     "at": 0,
     "text": "Three clients need the same application."
    },
    {
     "at": 5,
     "text": "BIG-IP is the virtual server in front. Behind it sits one pool member."
    },
    {
     "at": 10,
     "text": "Client A opens a TCP connection to the virtual server."
    },
    {
     "at": 13,
     "text": "Client A sends its HTTP request."
    },
    {
     "at": 15,
     "text": "BIG-IP opens a server-side TCP connection to the pool member."
    },
    {
     "at": 18,
     "text": "BIG-IP forwards the request and the pool member responds."
    },
    {
     "at": 22,
     "text": "BIG-IP returns the response to Client A."
    },
    {
     "at": 25,
     "text": "The transaction is complete. BIG-IP keeps the server-side connection open."
    },
    {
     "at": 32,
     "text": "The idle connection waits in the reuse pool for the next request."
    },
    {
     "at": 40,
     "text": "Client B opens its own client-side TCP connection."
    },
    {
     "at": 43,
     "text": "Client B sends its HTTP request."
    },
    {
     "at": 45.5,
     "text": "No new handshake. BIG-IP takes the idle server-side connection."
    },
    {
     "at": 47,
     "text": "Client B’s request travels over the reused connection."
    },
    {
     "at": 51.5,
     "text": "BIG-IP returns the response to Client B."
    },
    {
     "at": 54,
     "text": "The server-side connection goes back to the reuse pool."
    },
    {
     "at": 55,
     "text": "Client C opens its own client-side TCP connection."
    },
    {
     "at": 58,
     "text": "Client C sends its HTTP request."
    },
    {
     "at": 60.5,
     "text": "Again no new handshake. The same server-side connection is reused."
    },
    {
     "at": 62,
     "text": "Client C’s request travels over the reused connection."
    },
    {
     "at": 66.5,
     "text": "BIG-IP returns the response to Client C."
    },
    {
     "at": 69,
     "text": "The server-side connection goes back to the reuse pool."
    },
    {
     "at": 70,
     "text": "Three independent client-side connections."
    },
    {
     "at": 73.5,
     "text": "One server-side connection carried all three requests."
    },
    {
     "at": 77,
     "text": "One server-side TCP handshake instead of three."
    }
   ],
   "parts": [
    0,
    10,
    25,
    40,
    55,
    70
   ],
   "summary": {
    "clientsFrom": 70,
    "clientsTo": 73.5,
    "serverFrom": 73.5
   }
  },
  "body": [
   "OneConnect keeps idle server-side TCP connections open and reuses them for requests from other clients. The pool member handles fewer handshakes and far fewer concurrent connections.",
   "The source prefix mask decides who may share. At `0.0.0.0` any client can reuse any idle connection. Without SNAT the server sees the first client's address, so insert X-Forwarded-For."
  ],
  "further": {
   "label": "K7208, Overview of the OneConnect profile",
   "url": "https://my.f5.com/manage/s/article/K7208"
  }
 },
 "f5-vs-precedence": {
  "_id": "f5-vs-precedence",
  "vendorId": "f5",
  "vendor": "F5 BIG-IP",
  "product": "LTM",
  "date": "Mon 21 Dec 2026",
  "durationLabel": "60 sec",
  "title": "Virtual server precedence: destination, source, port",
  "template": "worked-table",
  "content": {
   "duration": 40,
   "exampleLabel": "INCOMING CONNECTION",
   "example": [
    {
     "label": "DESTINATION",
     "value": "192.0.2.10"
    },
    {
     "label": "SOURCE",
     "value": "10.1.1.12"
    },
    {
     "label": "PORT",
     "value": "443"
    }
   ],
   "tableLabel": "VIRTUAL SERVERS, COMPARED LEFT TO RIGHT",
   "columnWidths": ["1.13fr", "1fr", "44px"],
   "columns": [
    "DESTINATION",
    "SOURCE",
    "PORT"
   ],
   "rows": [
    {
     "name": "vs_a",
     "cells": [
      "192.0.2.0/24",
      "10.1.1.12/32",
      "443"
     ],
     "outAt": 1
    },
    {
     "name": "vs_b",
     "cells": [
      "192.0.2.10/32",
      "0.0.0.0/0",
      "*"
     ],
     "outAt": 2
    },
    {
     "name": "vs_c",
     "cells": [
      "192.0.2.10/32",
      "10.1.1.0/24",
      "*"
     ],
     "outAt": 3
    },
    {
     "name": "vs_d",
     "cells": [
      "192.0.2.10/32",
      "10.1.1.0/24",
      "443"
     ],
     "outAt": null
    }
   ],
   "steps": [
    {
     "at": 0,
     "caption": "Four virtual servers could take this connection. BIG-IP compares them left to right."
    },
    {
     "at": 8,
     "caption": "Destination. vs_a only matches a /24, so it drops out."
    },
    {
     "at": 18,
     "caption": "Source. vs_b accepts any source, so the two /24 matches stay."
    },
    {
     "at": 28,
     "caption": "Port. vs_c and vs_d tie so far. vs_d names port 443, so it takes the connection."
    }
   ]
  },
  "body": [
   "BIG-IP gives each new connection to one virtual server. It compares destination address first, then source address, then service port. At every step the most specific match stays and the rest drop out.",
   "Order beats detail. vs_a has an exact source and port, yet it loses at step 1: its destination is a /24."
  ],
  "further": {
   "label": "K14800, virtual server matching order",
   "url": "https://my.f5.com/manage/s/article/K14800"
  }
 }
};

/* Which insight each vendor shows on Today. A vendor with no built sample shows a placeholder. */
RR.data.today = {
 "f5": {
  "insightId": "f5-oneconnect"
 },
 "netscaler": {
  "vendor": "NETSCALER",
  "product": "ADC",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "75 sec",
  "title": "Understanding Load Balancing Methods"
 },
 "cloudflare": {
  "vendor": "CLOUDFLARE",
  "product": "Security",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "90 sec",
  "title": "Understanding Custom WAF Rules"
 },
 "aws": {
  "vendor": "AWS",
  "product": "Networking",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "75 sec",
  "title": "Understanding Target Groups"
 },
 "azure": {
  "vendor": "MICROSOFT AZURE",
  "product": "Networking",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "75 sec",
  "title": "Understanding Application Gateway Listeners"
 },
 "imperva": {
  "vendor": "IMPERVA",
  "product": "Security",
  "date": "Thu 24 Dec 2026",
  "durationLabel": "75 sec",
  "title": "Understanding Security Rule Order"
 }
};

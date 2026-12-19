export default function Art({ pair }: { pair: boolean }) {
  const id = pair ? "mint" : "sky";
  const color = pair ? "#049789" : "#3268ef";
  function paper(x: number, y: number, angle: number) {
    return (
      <g
        transform={`translate(${x} ${y}) rotate(${angle} 42 52)`}
        stroke={color}
        strokeWidth="1.6"
        strokeLinejoin="round"
      >
        <path
          d="M10 0H58L84 26V98Q84 108 74 108H10Q0 108 0 98V10Q0 0 10 0Z"
          fill={`url(#${id})`}
        />
        <path d="M58 0V19Q58 26 65 26H84" fill={pair ? "#93eadb" : "#98bfff"} />
        <path
          d="M16 25H39 M16 38H56 M16 80H61 M16 92H40"
          strokeWidth="4"
          opacity=".32"
          strokeLinecap="round"
        />
        <path
          d="M26 50L17 58L26 66M48 50L57 58L48 66M40 48L34 68"
          strokeWidth="3.3"
          fill="none"
          strokeLinecap="round"
        />
      </g>
    );
  }
  return (
    <svg viewBox="0 0 200 180" className="art" aria-hidden>
      <defs>
        <linearGradient id={id} x2=".35" y2="1">
          <stop stopColor="white" />
          <stop offset="1" stopColor={pair ? "#c4fbef" : "#d6e7ff"} />
        </linearGradient>
      </defs>
      <circle cx="103" cy="92" r="77" fill={color} opacity=".07" />
      <circle
        cx="103"
        cy="92"
        r="87"
        fill="none"
        stroke={color}
        opacity=".25"
        strokeDasharray="3 6"
      />
      {pair ? (
        <>
          {paper(29, 26, -10)}
          {paper(91, 42, 9)}
          <g transform="translate(95 105)">
            <circle r="28" fill={color} />
            <path
              d="M-15 -6H14L6 -14M15 6H-14L-6 14"
              stroke="white"
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth="4"
              fill="none"
            />
          </g>
        </>
      ) : (
        <>
          {paper(46, 29, -9)}
          <g stroke={color}>
            <path d="M140 119L168 147" strokeWidth="14" strokeLinecap="round" />
            <circle
              cx="120"
              cy="99"
              r="32"
              strokeWidth="7"
              fill="#ecf6ff"
              fillOpacity=".89"
            />
            <path
              d="M102 96Q104 84 117 81"
              fill="none"
              strokeWidth="4"
              strokeLinecap="round"
              opacity=".45"
            />
          </g>
        </>
      )}
      <path
        d="M154 18v14m-7-7h14M32 137v12m-6-6h12"
        stroke={color}
        strokeWidth="2.5"
      />
      <circle cx="19" cy="61" r="3" fill={color} />
    </svg>
  );
}

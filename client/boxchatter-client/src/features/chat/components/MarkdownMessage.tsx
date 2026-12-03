import { useState, type ReactNode } from 'react';
import { ActionIcon, Box, Tooltip } from '@mantine/core';
import { Check, Copy } from 'lucide-react';
import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import classes from '@/features/chat/components/Chat.module.css';

interface MarkdownMessageProps {
  content: string;
}

function CodeBlock({ children, className }: { children?: ReactNode; className?: string }) {
  const [copied, setCopied] = useState(false);
  const codeText = String(children ?? '').replace(/\n$/, '');
  const languageMatch = /language-(\w+)/.exec(className ?? '');
  const language = languageMatch?.[1] ?? 'code';

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(codeText);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      // Ignore clipboard errors in restricted contexts
    }
  };

  return (
    <Box className={classes.mdCodeBlock}>
      <Box className={classes.mdCodeHeader}>
        <span>{language}</span>
        <Tooltip label={copied ? 'Đã sao chép' : 'Sao chép mã'} withArrow>
          <ActionIcon
            size="xs"
            variant="subtle"
            color={copied ? 'teal' : 'gray'}
            onClick={() => void handleCopy()}
            aria-label="Sao chép đoạn mã"
          >
            {copied ? <Check size={12} /> : <Copy size={12} />}
          </ActionIcon>
        </Tooltip>
      </Box>
      <pre className={classes.mdPre}>
        <code className={className}>{codeText}</code>
      </pre>
    </Box>
  );
}

export function MarkdownMessage({ content }: MarkdownMessageProps) {
  return (
    <Box className={classes.mdContent}>
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        components={{
          a: ({ href, children }) => (
            <a href={href} target="_blank" rel="noopener noreferrer">
              {children}
            </a>
          ),
          code: ({ className, children, ...props }) => {
            const isBlock = Boolean(className) || String(children ?? '').includes('\n');
            if (!isBlock) {
              return (
                <code className={classes.mdInlineCode} {...props}>
                  {children}
                </code>
              );
            }
            return <CodeBlock className={className}>{children}</CodeBlock>;
          },
          pre: ({ children }) => <>{children}</>,
        }}
      >
        {content}
      </ReactMarkdown>
    </Box>
  );
}

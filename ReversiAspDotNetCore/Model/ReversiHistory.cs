////////////////////////////////////////////////////////////////////////////////
///	@file			ReversiHistory.cs
///	@brief			リバーシ履歴クラス実装ファイル
///	@author			Yuta Yoshinaga
///	@date			2020.07.27
///	$Version:		$
///	$Revision:		$
///
/// Copyright (c) 2020 Yuta Yoshinaga.
///
/// Released under the MIT License. See the LICENSE file for details.
////////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		ReversiHistory
	///	@brief		リバーシ履歴クラス
	///
	////////////////////////////////////////////////////////////////////////////////
	public class ReversiHistory
	{
		#region メンバ変数
		private ReversiPoint _point;					//!< ポイント
		private int _color;								//!< 色
		#endregion

		#region プロパティ
		///	@brief	手を打ったマスの座標
		public ReversiPoint point
		{
			get { return _point; }
			set { _point = value; }
		}
		///	@brief	手を打った石の色
		public int color
		{
			get { return _color; }
			set { _color = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ReversiHistory()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiHistory()
		{
			this.point = new ReversiPoint();
			this.reset();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リセット
		///	@fn				void reset()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reset()
		{
			this.point.x	= -1;
			this.point.y	= -1;
			this.color		= -1;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				ReversiHistory Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiHistory Clone()
		{
			return (ReversiHistory)MemberwiseClone();
		}
	}
}

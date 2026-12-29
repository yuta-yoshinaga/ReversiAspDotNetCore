////////////////////////////////////////////////////////////////////////////////
///	@file			ReversiPoint.cs
///	@brief			リバーシポイントクラス実装ファイル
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
	///	@class		ReversiPoint
	///	@brief		リバーシポイント
	///
	////////////////////////////////////////////////////////////////////////////////
	public class ReversiPoint
	{
		#region メンバ変数
		private int _x;								//!< X
		private int _y;								//!< Y
		#endregion

		#region プロパティ
		///	@brief	マスの X 座標
		public int x
		{
			get { return _x; }
			set { _x = value; }
		}
		///	@brief	マスの Y 座標
		public int y
		{
			get { return _y; }
			set { _y = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ReversiPoint()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPoint()
		{
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				ReversiPoint Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPoint Clone()
		{
			return (ReversiPoint)MemberwiseClone();
		}
	}
}
